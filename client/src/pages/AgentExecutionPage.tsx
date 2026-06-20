import { useCallback, useEffect, useRef, useState } from 'react'
import { useSearchParams } from 'react-router-dom'
import {
  getPayments,
  getReviewQueue,
  getToolAudits,
  getWorkflowRun,
  investigatePayment,
  streamWorkflowSteps,
} from '../api/client'
import type { AgentDecision, AgentStep, IncomingPayment, WorkflowRun } from '../api/types'
import { enumKey } from '../utils/enumValue'
import { AgentDecisionCard } from '../components/AgentDecisionCard'
import { AgentTimeline } from '../components/AgentTimeline'
import { ToolAuditTable } from '../components/ToolAuditTable'

function sortSteps(steps: AgentStep[]) {
  return [...steps].sort(
    (a, b) => new Date(a.timestamp).getTime() - new Date(b.timestamp).getTime(),
  )
}

function mergeSteps(existing: AgentStep[], incoming: AgentStep[]) {
  const byId = new Map(existing.map((step) => [step.id, step]))
  for (const step of incoming) {
    byId.set(step.id, step)
  }
  return sortSteps([...byId.values()])
}

export function AgentExecutionPage() {
  const [searchParams, setSearchParams] = useSearchParams()
  const runIdParam = searchParams.get('runId')
  const paymentIdParam = searchParams.get('paymentId')

  const [payments, setPayments] = useState<IncomingPayment[]>([])
  const [selectedPaymentId, setSelectedPaymentId] = useState(paymentIdParam ?? '')
  const [run, setRun] = useState<WorkflowRun | null>(null)
  const [decision, setDecision] = useState<AgentDecision | null>(null)
  const [steps, setSteps] = useState<AgentStep[]>([])
  const [reviewItemId, setReviewItemId] = useState<string | null>(null)
  const [loading, setLoading] = useState(false)
  const [streaming, setStreaming] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [showAudits, setShowAudits] = useState(false)
  const [audits, setAudits] = useState<Awaited<ReturnType<typeof getToolAudits>>>([])
  const streamCleanupRef = useRef<(() => void) | null>(null)

  const addStep = useCallback((step: AgentStep) => {
    setSteps((prev) => mergeSteps(prev, [step]))
  }, [])

  useEffect(() => {
    void getPayments().then(setPayments).catch(() => {})
  }, [])

  const applyRunDetail = useCallback(async (runId: string, replaceSteps: boolean) => {
    const detail = await getWorkflowRun(runId)
    setRun(detail.run)
    setDecision(detail.decision)

    if (replaceSteps) {
      setSteps(sortSteps(detail.steps))
    } else {
      setSteps((prev) => mergeSteps(prev, detail.steps))
    }

    if (enumKey(detail.run.status, 'workflowRunStatus') === 'escalated') {
      const queue = await getReviewQueue()
      const item = queue.find((q) => q.workflowRunId === runId)
      setReviewItemId(item?.id ?? null)
    } else {
      setReviewItemId(null)
    }

    const toolAudits = await getToolAudits(runId)
    setAudits(toolAudits)

    return detail
  }, [])

  const startStream = useCallback(
    (runId: string) => {
      setStreaming(true)

      const closeStream = streamWorkflowSteps(
        runId,
        addStep,
        () => setStreaming(false),
      )

      const poll = setInterval(async () => {
        try {
          const detail = await getWorkflowRun(runId)
          setRun(detail.run)
          setDecision(detail.decision)
          setSteps((prev) => mergeSteps(prev, detail.steps))

          if (enumKey(detail.run.status, 'workflowRunStatus') !== 'running') {
            clearInterval(poll)
            closeStream()
            setStreaming(false)

            if (enumKey(detail.run.status, 'workflowRunStatus') === 'escalated') {
              const queue = await getReviewQueue()
              const item = queue.find((q) => q.workflowRunId === runId)
              setReviewItemId(item?.id ?? null)
            }

            const toolAudits = await getToolAudits(runId)
            setAudits(toolAudits)
          }
        } catch {
          /* keep polling */
        }
      }, 800)

      return () => {
        clearInterval(poll)
        closeStream()
        setStreaming(false)
      }
    },
    [addStep],
  )

  useEffect(() => {
    if (!runIdParam) return

    let cancelled = false

    setLoading(true)
    setError(null)
    setSteps([])
    setRun(null)
    setDecision(null)
    streamCleanupRef.current?.()
    streamCleanupRef.current = null

    void (async () => {
      try {
        await applyRunDetail(runIdParam, true)
        if (cancelled) return
        streamCleanupRef.current = startStream(runIdParam)
      } catch (err) {
        if (!cancelled) {
          setError(err instanceof Error ? err.message : 'Failed to load run')
        }
      } finally {
        if (!cancelled) setLoading(false)
      }
    })()

    return () => {
      cancelled = true
      streamCleanupRef.current?.()
      streamCleanupRef.current = null
    }
  }, [runIdParam, applyRunDetail, startStream])

  const handleInvestigate = async () => {
    if (!selectedPaymentId) return
    setLoading(true)
    setError(null)
    setRun(null)
    setDecision(null)
    setSteps([])
    streamCleanupRef.current?.()
    streamCleanupRef.current = null

    try {
      const result = await investigatePayment(selectedPaymentId)
      setSearchParams({ runId: result.runId, paymentId: selectedPaymentId })
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Investigation failed')
    } finally {
      setLoading(false)
    }
  }

  return (
    <div className="page">
      <header className="page-header">
        <div>
          <h2>Agent Execution</h2>
          <p className="page-subtitle">Live investigation timeline, structured decision, and tool audit.</p>
        </div>
      </header>

      {error && <div className="error-banner">{error}</div>}

      <section className="panel">
        <div className="form-row">
          <label>
            Payment
            <select
              value={selectedPaymentId}
              onChange={(e) => setSelectedPaymentId(e.target.value)}
              disabled={loading || streaming}
            >
              <option value="">Select payment…</option>
              {payments.map((p) => (
                <option key={p.id} value={p.id}>
                  {p.scenarioId} — {p.senderName} ({p.currency} {p.amount})
                </option>
              ))}
            </select>
          </label>
          <button
            type="button"
            className="primary-btn"
            disabled={!selectedPaymentId || loading || streaming}
            onClick={() => void handleInvestigate()}
          >
            {loading || streaming ? 'Investigating…' : 'Start Investigation'}
          </button>
        </div>
      </section>

      <div className="layout">
        <div className="layout-main">
          <AgentTimeline steps={steps} running={streaming || loading} />
          {run && (
            <section className="panel">
              <div className="panel-header">
                <h2>Tool Audit</h2>
                <button type="button" className="secondary-btn" onClick={() => setShowAudits((v) => !v)}>
                  {showAudits ? 'Hide' : 'Show'}
                </button>
              </div>
              {showAudits && <ToolAuditTable audits={audits} showRunLink={false} />}
            </section>
          )}
        </div>
        <aside className="layout-side">
          <AgentDecisionCard run={run} decision={decision} reviewItemId={reviewItemId} />
        </aside>
      </div>
    </div>
  )
}

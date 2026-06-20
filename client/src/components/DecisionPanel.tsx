import type { WorkflowRun } from '../api/types'
import { enumKey, enumValue, formatDecisionType } from '../utils/enumValue'

interface Props {
  run: WorkflowRun | null
}

function displayDecision(decision: unknown) {
  return formatDecisionType(decision)
}

function statusClass(status: unknown) {
  switch (enumKey(status, 'workflowRunStatus')) {
    case 'posted':
      return 'status-posted'
    case 'escalated':
      return 'status-escalated'
    case 'failed':
      return 'status-failed'
    default:
      return 'status-running'
  }
}

export function DecisionPanel({ run }: Props) {
  if (!run) {
    return (
      <section className="panel decision-panel decision-panel--empty">
        <h2>Decision</h2>
        <p className="empty-state">No workflow run yet.</p>
      </section>
    )
  }

  const confidence = run.confidence ?? 0

  const runStatus = enumValue(run.status, 'workflowRunStatus')

  return (
    <section className="panel decision-panel">
      <h2>Decision</h2>

      <div className={`status-pill ${statusClass(run.status)}`}>{runStatus}</div>

      <div className="decision-grid">
        <div className="decision-field">
          <span className="label">Type</span>
          <span className="value decision-type">{displayDecision(run.decision)}</span>
        </div>

        <div className="decision-field">
          <span className="label">Confidence</span>
          <div className="confidence-wrap">
            <span className="value confidence-value">{confidence}%</span>
            <div className="confidence-bar">
              <div
                className="confidence-fill"
                style={{ width: `${Math.min(confidence, 100)}%` }}
              />
            </div>
          </div>
        </div>

        {run.erpDocumentId && (
          <div className="decision-field">
            <span className="label">ERP Document</span>
            <span className="value mono">{run.erpDocumentId}</span>
          </div>
        )}

        {run.escalationReason && (
          <div className="decision-field decision-field--full">
            <span className="label">Escalation</span>
            <span className="value escalation-reason">{run.escalationReason}</span>
          </div>
        )}
      </div>
    </section>
  )
}

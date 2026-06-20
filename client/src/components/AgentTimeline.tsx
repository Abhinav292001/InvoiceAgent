import type { AgentStep } from '../api/types'

interface Props {
  steps: AgentStep[]
  running: boolean
}

const stepIcons: Record<string, string> = {
  PaymentReceived: '💰',
  InvoiceQuery: '📋',
  EmailSearch: '📧',
  Allocation: '🧮',
  Decision: '🧠',
  ErpPost: '📤',
  Escalation: '⚠️',
  AuditComplete: '✅',
  CustomerLookup: '👤',
  ToolCall: '🔧',
  System: '⚙️',
}

function formatTime(timestamp: string) {
  return new Date(timestamp).toLocaleTimeString(undefined, {
    hour: '2-digit',
    minute: '2-digit',
    second: '2-digit',
  })
}

function parseDetail(detailJson: string | null): Record<string, unknown> | null {
  if (!detailJson) return null
  try {
    return JSON.parse(detailJson) as Record<string, unknown>
  } catch {
    return null
  }
}

export function AgentTimeline({ steps, running }: Props) {
  return (
    <section className="panel timeline-panel">
      <div className="panel-header">
        <h2>Agent Timeline</h2>
        {running && <span className="live-badge">Live</span>}
      </div>

      {steps.length === 0 ? (
        <p className="empty-state">
          Run a reconciliation to see the agent gather context, decide, and act.
        </p>
      ) : (
        <ol className="timeline">
          {steps.map((step, index) => {
            const detail = parseDetail(step.detailJson)
            const isDecision = step.stepType === 'Decision'
            const isLast = index === steps.length - 1

            return (
              <li key={step.id} className={`timeline-item ${isLast ? 'timeline-item--latest' : ''}`}>
                <div className="timeline-marker">
                  <span className="timeline-icon">{stepIcons[step.stepType] ?? '•'}</span>
                </div>
                <div className="timeline-content">
                  <time className="timeline-time">{formatTime(step.timestamp)}</time>
                  <p className="timeline-action">{step.action}</p>
                  <p className="timeline-source">{step.source}</p>

                  {isDecision && detail && (
                    <div className="decision-inline">
                      {typeof detail.reason === 'string' && (
                        <p className="rationale">{detail.reason}</p>
                      )}
                      {typeof detail.rationale === 'string' && (
                        <p className="rationale">{detail.rationale}</p>
                      )}
                    </div>
                  )}

                  {detail && step.stepType === 'ErpPost' && typeof detail.erpDocumentId === 'string' && (
                    <p className="detail-chip">ERP: {detail.erpDocumentId}</p>
                  )}
                </div>
              </li>
            )
          })}
        </ol>
      )}
    </section>
  )
}

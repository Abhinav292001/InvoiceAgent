import { Link } from 'react-router-dom'
import type { AgentDecision, WorkflowRun } from '../api/types'
import { enumKey, enumValue, formatDecisionType } from '../utils/enumValue'

interface Props {
  run: WorkflowRun | null
  decision: AgentDecision | null
  reviewItemId?: string | null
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

export function AgentDecisionCard({ run, decision, reviewItemId }: Props) {
  if (!run) {
    return (
      <section className="panel decision-panel decision-panel--empty">
        <h2>Agent Decision</h2>
        <p className="empty-state">No investigation run yet.</p>
      </section>
    )
  }

  const confidence = decision?.confidence ?? run.confidence ?? 0

  const runStatus = enumValue(run.status, 'workflowRunStatus')

  return (
    <section className="panel decision-panel">
      <h2>Agent Decision</h2>
      <div className={`status-pill ${statusClass(run.status)}`}>{runStatus}</div>

      <div className="decision-grid">
        <div className="decision-field">
          <span className="label">Type</span>
          <span className="value decision-type">
            {displayDecision(decision?.decision ?? run.decision)}
          </span>
        </div>

        <div className="decision-field">
          <span className="label">Confidence</span>
          <div className="confidence-wrap">
            <span className="value confidence-value">{confidence}%</span>
            <div className="confidence-bar">
              <div className="confidence-fill" style={{ width: `${Math.min(confidence, 100)}%` }} />
            </div>
          </div>
        </div>

        {decision?.reason && (
          <div className="decision-field decision-field--full">
            <span className="label">Reason</span>
            <span className="value">{decision.reason}</span>
          </div>
        )}

        {decision?.recommendedAction && (
          <div className="decision-field decision-field--full">
            <span className="label">Recommended Action</span>
            <span className="value">{decision.recommendedAction}</span>
          </div>
        )}

        {decision?.evidence && decision.evidence.length > 0 && (
          <div className="decision-field decision-field--full">
            <span className="label">Evidence</span>
            <ul className="evidence-list">
              {decision.evidence.map((e) => (
                <li key={e}>{e}</li>
              ))}
            </ul>
          </div>
        )}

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

        {reviewItemId && (
          <div className="decision-field decision-field--full">
            <Link to={`/review?itemId=${reviewItemId}`} className="link-btn">
              View in Human Review Queue →
            </Link>
          </div>
        )}
      </div>
    </section>
  )
}

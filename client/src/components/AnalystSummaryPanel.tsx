import type { AnalystSummary } from '../api/types'
import { enumKey, enumValue } from '../utils/enumValue'

interface Props {
  summary: AnalystSummary | null
}

function riskClass(level: unknown) {
  switch (enumKey(level, 'riskLevel')) {
    case 'low':
      return 'risk-low'
    case 'medium':
      return 'risk-medium'
    default:
      return 'risk-high'
  }
}

export function AnalystSummaryPanel({ summary }: Props) {
  if (!summary) {
    return (
      <section className="panel">
        <h2>Analyst Summary</h2>
        <p className="empty-state">No analyst summary for this case.</p>
      </section>
    )
  }

  return (
    <section className="panel analyst-panel">
      <div className="panel-header">
        <h2>Analyst Summary</h2>
        <span className={`risk-badge ${riskClass(summary.riskLevel)}`}>
          {enumValue(summary.riskLevel, 'riskLevel')}
        </span>
      </div>

      <p className="summary-text">{summary.summary}</p>

      <div className="summary-section">
        <h3>Suggested Action</h3>
        <p>{summary.suggestedAction}</p>
      </div>

      {summary.evidenceReviewed.length > 0 && (
        <div className="summary-section">
          <h3>Evidence Reviewed</h3>
          <ul>
            {summary.evidenceReviewed.map((e) => (
              <li key={e}>{e}</li>
            ))}
          </ul>
        </div>
      )}

      {summary.invoicesReviewed.length > 0 && (
        <div className="summary-section">
          <h3>Invoices Reviewed</h3>
          <ul>
            {summary.invoicesReviewed.map((i) => (
              <li key={i}>{i}</li>
            ))}
          </ul>
        </div>
      )}

      {summary.customerHistoryReviewed.length > 0 && (
        <div className="summary-section">
          <h3>Customer History</h3>
          <ul>
            {summary.customerHistoryReviewed.map((c) => (
              <li key={c}>{c}</li>
            ))}
          </ul>
        </div>
      )}
    </section>
  )
}

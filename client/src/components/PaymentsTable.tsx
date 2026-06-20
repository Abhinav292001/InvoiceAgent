import { Link } from 'react-router-dom'
import type { IncomingPayment } from '../api/types'
import { enumKey, enumValue } from '../utils/enumValue'

interface Props {
  payments: IncomingPayment[]
  onInvestigate: (payment: IncomingPayment) => void
  investigatingId: string | null
}

const scenarioLabels: Record<string, string> = {
  S1: 'Exact Match',
  S2: 'Partial Payment',
  S3: 'Duplicate',
  S4: 'Unknown Sender',
  S5: 'No Remittance',
  S6: 'FX Mismatch',
}

function formatMoney(amount: number, currency: string) {
  return new Intl.NumberFormat(undefined, { style: 'currency', currency }).format(amount)
}

function formatTime(ts: string) {
  return new Date(ts).toLocaleString(undefined, {
    month: 'short',
    day: 'numeric',
    hour: '2-digit',
    minute: '2-digit',
  })
}

function statusClass(status: unknown) {
  switch (enumKey(status, 'paymentStatus')) {
    case 'posted':
      return 'badge-posted'
    case 'escalated':
      return 'badge-escalated'
    case 'investigating':
      return 'badge-running'
    case 'failed':
      return 'badge-failed'
    default:
      return 'badge-pending'
  }
}

export function PaymentsTable({ payments, onInvestigate, investigatingId }: Props) {
  if (payments.length === 0) {
    return <p className="empty-state">No payments in queue.</p>
  }

  return (
    <div className="table-wrap">
      <table className="data-table">
        <thead>
          <tr>
            <th>Received</th>
            <th>Sender</th>
            <th>Amount</th>
            <th>Reference</th>
            <th>Scenario</th>
            <th>Status</th>
            <th />
          </tr>
        </thead>
        <tbody>
          {payments.map((p) => {
            const status = enumValue(p.status, 'paymentStatus')
            const isInvestigating = enumKey(p.status, 'paymentStatus') === 'investigating'

            return (
              <tr key={p.id}>
                <td className="mono">{formatTime(p.receivedAt)}</td>
                <td>{p.senderName}</td>
                <td className="mono">{formatMoney(p.amount, p.currency)}</td>
                <td className="mono">{p.paymentReference}</td>
                <td>
                  <span className="scenario-badge">{scenarioLabels[p.scenarioId] ?? p.scenarioId}</span>
                </td>
                <td>
                  <span className={`status-badge ${statusClass(p.status)}`}>{status}</span>
                </td>
                <td className="actions-cell">
                  <button
                    type="button"
                    className="secondary-btn"
                    disabled={investigatingId === p.id || isInvestigating}
                    onClick={() => onInvestigate(p)}
                  >
                    {investigatingId === p.id ? 'Starting…' : 'Investigate'}
                  </button>
                  <Link to={`/execution?paymentId=${p.id}`} className="link-btn">
                    View
                  </Link>
                </td>
              </tr>
            )
          })}
        </tbody>
      </table>
    </div>
  )
}

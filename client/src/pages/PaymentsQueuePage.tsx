import { useCallback, useEffect, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { getPayments, investigatePayment } from '../api/client'
import type { IncomingPayment } from '../api/types'
import { PaymentsTable } from '../components/PaymentsTable'

export function PaymentsQueuePage() {
  const navigate = useNavigate()
  const [payments, setPayments] = useState<IncomingPayment[]>([])
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState<string | null>(null)
  const [investigatingId, setInvestigatingId] = useState<string | null>(null)

  const load = useCallback(async () => {
    setLoading(true)
    setError(null)
    try {
      setPayments(await getPayments())
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to load payments')
    } finally {
      setLoading(false)
    }
  }, [])

  useEffect(() => {
    void load()
    const interval = setInterval(() => void load(), 5000)
    return () => clearInterval(interval)
  }, [load])

  const handleInvestigate = async (payment: IncomingPayment) => {
    setInvestigatingId(payment.id)
    setError(null)
    try {
      const result = await investigatePayment(payment.id)
      navigate(`/execution?runId=${result.runId}&paymentId=${payment.id}`)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Investigation failed to start')
    } finally {
      setInvestigatingId(null)
    }
  }

  return (
    <div className="page">
      <header className="page-header">
        <div>
          <h2>Payments Queue</h2>
          <p className="page-subtitle">Incoming payments awaiting AR investigation and cash application.</p>
        </div>
        <button type="button" className="secondary-btn" onClick={() => void load()} disabled={loading}>
          Refresh
        </button>
      </header>

      {error && <div className="error-banner">{error}</div>}

      <section className="panel">
        {loading && payments.length === 0 ? (
          <p className="empty-state">Loading payments…</p>
        ) : (
          <PaymentsTable
            payments={payments}
            onInvestigate={handleInvestigate}
            investigatingId={investigatingId}
          />
        )}
      </section>
    </div>
  )
}

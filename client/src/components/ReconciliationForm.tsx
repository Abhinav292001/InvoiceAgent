interface Props {
  payerId: string
  paymentReference: string
  loading: boolean
  onPayerIdChange: (value: string) => void
  onPaymentReferenceChange: (value: string) => void
  onSubmit: () => void
}

export function ReconciliationForm({
  payerId,
  paymentReference,
  loading,
  onPayerIdChange,
  onPaymentReferenceChange,
  onSubmit,
}: Props) {
  return (
    <section className="panel form-panel">
      <h2>Start Reconciliation</h2>
      <p className="panel-subtitle">
        Triggers the agent workflow against mock Invoice, Email, Customer, and ERP tools.
      </p>

      <div className="form-grid">
        <label>
          Payer ID
          <input
            type="text"
            value={payerId}
            onChange={(e) => onPayerIdChange(e.target.value)}
            placeholder="acme"
            disabled={loading}
          />
        </label>
        <label>
          Payment Reference
          <input
            type="text"
            value={paymentReference}
            onChange={(e) => onPaymentReferenceChange(e.target.value)}
            placeholder="REM-2026-0618"
            disabled={loading}
          />
        </label>
      </div>

      <button type="button" className="primary-btn" onClick={onSubmit} disabled={loading}>
        {loading ? 'Running agent…' : 'Run Reconciliation Workflow'}
      </button>
    </section>
  )
}

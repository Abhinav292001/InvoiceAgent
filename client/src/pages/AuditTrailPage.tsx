import { useCallback, useEffect, useState } from 'react'
import { getAuditTrail } from '../api/client'
import type { ToolCallAudit } from '../api/types'
import { ToolAuditTable } from '../components/ToolAuditTable'

export function AuditTrailPage() {
  const [audits, setAudits] = useState<ToolCallAudit[]>([])
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState<string | null>(null)
  const [filter, setFilter] = useState('')

  const load = useCallback(async () => {
    setLoading(true)
    setError(null)
    try {
      setAudits(await getAuditTrail(200))
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to load audit trail')
    } finally {
      setLoading(false)
    }
  }, [])

  useEffect(() => {
    void load()
  }, [load])

  const filtered = audits.filter((a) => {
    if (!filter.trim()) return true
    const q = filter.toLowerCase()
    return (
      a.toolName.toLowerCase().includes(q) ||
      a.method.toLowerCase().includes(q) ||
      a.reason.toLowerCase().includes(q) ||
      a.inputJson.toLowerCase().includes(q)
    )
  })

  return (
    <div className="page">
      <header className="page-header">
        <div>
          <h2>Audit Trail</h2>
          <p className="page-subtitle">Structured tool call history across all investigation runs.</p>
        </div>
        <button type="button" className="secondary-btn" onClick={() => void load()} disabled={loading}>
          Refresh
        </button>
      </header>

      {error && <div className="error-banner">{error}</div>}

      <section className="panel">
        <div className="form-row">
          <label className="filter-label">
            Filter
            <input
              type="search"
              placeholder="Tool, method, reason…"
              value={filter}
              onChange={(e) => setFilter(e.target.value)}
            />
          </label>
          <span className="record-count">{filtered.length} records</span>
        </div>

        {loading ? (
          <p className="empty-state">Loading audit trail…</p>
        ) : (
          <ToolAuditTable audits={filtered} />
        )}
      </section>
    </div>
  )
}

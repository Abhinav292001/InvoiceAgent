import { useCallback, useEffect, useState } from 'react'
import { useSearchParams } from 'react-router-dom'
import { approveReview, getReviewItem, getReviewQueue, rejectReview } from '../api/client'
import type { ReviewQueueDetail, ReviewQueueItem } from '../api/types'
import { AnalystSummaryPanel } from '../components/AnalystSummaryPanel'
import { enumKey, enumValue, formatDecisionType } from '../utils/enumValue'

function displayDecision(decision: unknown) {
  return formatDecisionType(decision)
}

function statusClass(status: unknown) {
  switch (enumKey(status, 'reviewQueueStatus')) {
    case 'approved':
      return 'badge-posted'
    case 'rejected':
      return 'badge-failed'
    case 'inreview':
      return 'badge-running'
    default:
      return 'badge-pending'
  }
}

export function HumanReviewQueuePage() {
  const [searchParams] = useSearchParams()
  const itemIdParam = searchParams.get('itemId')

  const [items, setItems] = useState<ReviewQueueItem[]>([])
  const [selected, setSelected] = useState<ReviewQueueDetail | null>(null)
  const [loading, setLoading] = useState(true)
  const [actionLoading, setActionLoading] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [notes, setNotes] = useState('')

  const loadQueue = useCallback(async () => {
    setLoading(true)
    setError(null)
    try {
      setItems(await getReviewQueue())
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to load review queue')
    } finally {
      setLoading(false)
    }
  }, [])

  const loadDetail = useCallback(async (id: string) => {
    try {
      setSelected(await getReviewItem(id))
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to load review item')
    }
  }, [])

  useEffect(() => {
    void loadQueue()
  }, [loadQueue])

  useEffect(() => {
    if (itemIdParam) void loadDetail(itemIdParam)
  }, [itemIdParam, loadDetail])

  const handleSelect = (item: ReviewQueueItem) => {
    void loadDetail(item.id)
  }

  const handleApprove = async () => {
    if (!selected) return
    setActionLoading(true)
    try {
      await approveReview(selected.item.id, notes || undefined)
      await loadQueue()
      await loadDetail(selected.item.id)
      setNotes('')
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Approve failed')
    } finally {
      setActionLoading(false)
    }
  }

  const handleReject = async () => {
    if (!selected) return
    setActionLoading(true)
    try {
      await rejectReview(selected.item.id, notes || undefined)
      await loadQueue()
      await loadDetail(selected.item.id)
      setNotes('')
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Reject failed')
    } finally {
      setActionLoading(false)
    }
  }

  return (
    <div className="page">
      <header className="page-header">
        <div>
          <h2>Human Review Queue</h2>
          <p className="page-subtitle">Escalated cases with analyst summaries for manager approval.</p>
        </div>
        <button type="button" className="secondary-btn" onClick={() => void loadQueue()} disabled={loading}>
          Refresh
        </button>
      </header>

      {error && <div className="error-banner">{error}</div>}

      <div className="review-layout">
        <section className="panel review-list">
          <h2>Queue</h2>
          {loading && items.length === 0 ? (
            <p className="empty-state">Loading…</p>
          ) : items.length === 0 ? (
            <p className="empty-state">No items pending review.</p>
          ) : (
            <ul className="review-items">
              {items.map((item) => (
                <li key={item.id}>
                  <button
                    type="button"
                    className={`review-item-btn ${selected?.item.id === item.id ? 'review-item-btn--active' : ''}`}
                    onClick={() => handleSelect(item)}
                  >
                    <span className="decision-type">{displayDecision(item.decision)}</span>
                    <span className="review-meta">{item.confidence}% · P{item.priority}</span>
                    <span className={`status-badge ${statusClass(item.status)}`}>
                      {enumValue(item.status, 'reviewQueueStatus')}
                    </span>
                  </button>
                </li>
              ))}
            </ul>
          )}
        </section>

        <div className="review-detail">
          {selected ? (
            <>
              <section className="panel">
                <h2>Review Item</h2>
                <div className="decision-grid">
                  <div className="decision-field">
                    <span className="label">Decision</span>
                    <span className="value decision-type">{displayDecision(selected.item.decision)}</span>
                  </div>
                  <div className="decision-field">
                    <span className="label">Confidence</span>
                    <span className="value">{selected.item.confidence}%</span>
                  </div>
                  <div className="decision-field">
                    <span className="label">Status</span>
                    <span className={`status-badge ${statusClass(selected.item.status)}`}>
                      {enumValue(selected.item.status, 'reviewQueueStatus')}
                    </span>
                  </div>
                </div>

                {enumKey(selected.item.status, 'reviewQueueStatus') === 'pending' && (
                  <div className="review-actions">
                    <textarea
                      placeholder="Review notes (optional)"
                      value={notes}
                      onChange={(e) => setNotes(e.target.value)}
                      rows={2}
                    />
                    <div className="action-row">
                      <button
                        type="button"
                        className="primary-btn"
                        disabled={actionLoading}
                        onClick={() => void handleApprove()}
                      >
                        Approve
                      </button>
                      <button
                        type="button"
                        className="danger-btn"
                        disabled={actionLoading}
                        onClick={() => void handleReject()}
                      >
                        Reject
                      </button>
                    </div>
                  </div>
                )}

                {selected.item.reviewNotes && (
                  <p className="review-notes">Notes: {selected.item.reviewNotes}</p>
                )}
              </section>

              <AnalystSummaryPanel summary={selected.analystSummary} />
            </>
          ) : (
            <section className="panel">
              <p className="empty-state">Select a review item to see the analyst summary.</p>
            </section>
          )}
        </div>
      </div>
    </div>
  )
}

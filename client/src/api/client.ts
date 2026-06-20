import type {
  AgentStep,
  AnalystSummary,
  EscalationRecord,
  IncomingPayment,
  InvestigateResponse,
  ReconciliationRequest,
  ReviewQueueDetail,
  ReviewQueueItem,
  ToolCallAudit,
  WorkflowRun,
  WorkflowRunDetail,
} from './types'

const API_BASE = import.meta.env.VITE_API_URL ?? ''

async function request<T>(path: string, init?: RequestInit): Promise<T> {
  const response = await fetch(`${API_BASE}${path}`, {
    ...init,
    headers: {
      'Content-Type': 'application/json',
      ...init?.headers,
    },
  })

  if (!response.ok) {
    const text = await response.text()
    throw new Error(text || `Request failed (${response.status})`)
  }

  if (response.status === 204) return undefined as T
  return response.json() as Promise<T>
}

export function getPayments() {
  return request<IncomingPayment[]>('/api/payments')
}

export function getPayment(id: string) {
  return request<IncomingPayment>(`/api/payments/${id}`)
}

export function investigatePayment(id: string) {
  return request<InvestigateResponse>(`/api/payments/${id}/investigate`, { method: 'POST' })
}

export function getWorkflowRuns() {
  return request<WorkflowRun[]>('/api/workflows')
}

export function getWorkflowRun(runId: string) {
  return request<WorkflowRunDetail>(`/api/workflows/${runId}`)
}

export function getToolAudits(runId: string) {
  return request<ToolCallAudit[]>(`/api/workflows/${runId}/tool-audits`)
}

export function getAuditTrail(limit = 100) {
  return request<ToolCallAudit[]>(`/api/audit?limit=${limit}`)
}

export function getReviewQueue() {
  return request<ReviewQueueItem[]>('/api/review-queue')
}

export function getReviewItem(id: string) {
  return request<ReviewQueueDetail>(`/api/review-queue/${id}`)
}

export function approveReview(id: string, notes?: string) {
  return request<void>(`/api/review-queue/${id}/approve`, {
    method: 'POST',
    body: JSON.stringify({ notes }),
  })
}

export function rejectReview(id: string, notes?: string) {
  return request<void>(`/api/review-queue/${id}/reject`, {
    method: 'POST',
    body: JSON.stringify({ notes }),
  })
}

export function startReconciliation(body: ReconciliationRequest) {
  return request<{ runId: string; paymentId: string }>('/api/workflows/reconciliation', {
    method: 'POST',
    body: JSON.stringify(body),
  })
}

export function getEscalations() {
  return request<EscalationRecord[]>('/api/escalations')
}

export function streamWorkflowSteps(
  runId: string,
  onStep: (step: AgentStep) => void,
  onError?: (error: Event) => void,
): () => void {
  const source = new EventSource(`${API_BASE}/api/workflows/${runId}/steps/stream`)

  source.onmessage = (event) => {
    try {
      const raw = JSON.parse(event.data) as Record<string, unknown>
      onStep({
        id: String(raw.id),
        timestamp: String(raw.timestamp),
        action: String(raw.action),
        source: String(raw.source),
        stepType: String(raw.stepType),
        detailJson: raw.detailJson != null ? String(raw.detailJson) : null,
      })
    } catch {
      /* ignore malformed events */
    }
  }

  source.onerror = (event) => {
    onError?.(event)
    source.close()
  }

  return () => source.close()
}

export type { AnalystSummary, WorkflowRunDetail }

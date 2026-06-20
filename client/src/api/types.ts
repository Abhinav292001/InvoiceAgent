export interface ReconciliationRequest {
  payerId?: string
  paymentReference?: string
}

export interface IncomingPayment {
  id: string
  scenarioId: string
  senderName: string
  amount: number
  currency: string
  paymentReference: string
  payerId: string | null
  status: string
  receivedAt: string
}

export interface WorkflowRun {
  id: string
  status: string
  decision: string | null
  confidence: number | null
  erpDocumentId: string | null
  escalationReason: string | null
  paymentId: string | null
  scenarioId: string | null
  startedAt: string
  completedAt: string | null
}

export interface AgentStep {
  id: string
  timestamp: string
  action: string
  source: string
  stepType: string
  detailJson: string | null
}

export interface AgentDecision {
  decision: string
  confidence: number
  reason: string
  evidence: string[]
  recommendedAction: string
}

export interface AnalystSummary {
  id: string
  workflowRunId: string
  summary: string
  evidenceReviewed: string[]
  invoicesReviewed: string[]
  customerHistoryReviewed: string[]
  suggestedAction: string
  riskLevel: string
  createdAt: string
}

export interface WorkflowRunDetail {
  run: WorkflowRun
  steps: AgentStep[]
  decision: AgentDecision | null
  analystSummary: AnalystSummary | null
}

export interface ToolCallAudit {
  id: string
  workflowRunId: string
  toolName: string
  method: string
  inputJson: string
  outputJson: string
  reason: string
  durationMs: number
  timestamp: string
}

export interface ReviewQueueItem {
  id: string
  workflowRunId: string
  paymentId: string
  decision: string
  confidence: number
  status: string
  assignedTo: string | null
  priority: number
  reviewNotes: string | null
  createdAt: string
  resolvedAt: string | null
}

export interface ReviewQueueDetail {
  item: ReviewQueueItem
  analystSummary: AnalystSummary | null
  workflowRun: WorkflowRun | null
}

export interface InvestigateResponse {
  runId: string
  paymentId: string
  message: string
}

export interface EscalationRecord {
  id: string
  workflowRunId: string
  createdAt: string
  reason: string
  suggestedResolution: string | null
}

const enumNames: Record<string, Record<number, string>> = {
  paymentStatus: {
    0: 'Pending',
    1: 'Investigating',
    2: 'Posted',
    3: 'Escalated',
    4: 'Failed',
  },
  workflowRunStatus: {
    0: 'Running',
    1: 'Posted',
    2: 'Escalated',
    3: 'Failed',
  },
  reviewQueueStatus: {
    0: 'Pending',
    1: 'InReview',
    2: 'Approved',
    3: 'Rejected',
  },
  riskLevel: {
    0: 'Low',
    1: 'Medium',
    2: 'High',
  },
  matchDecisionType: {
    0: 'SingleInvoiceMatch',
    1: 'MultiInvoiceMatch',
    2: 'PartialMatch',
    3: 'NoMatch',
    4: 'ReviewRequired',
    5: 'AutoMatch',
    6: 'PartialPayment',
    7: 'DuplicatePayment',
    8: 'LikelyMatch',
    9: 'Escalate',
    10: 'FxMatch',
  },
}

export function enumValue(value: unknown, mapKey?: keyof typeof enumNames): string {
  if (typeof value === 'string') return value
  if (typeof value === 'number' && mapKey) {
    return enumNames[mapKey][value] ?? String(value)
  }
  return value == null ? '' : String(value)
}

export function enumKey(value: unknown, mapKey?: keyof typeof enumNames): string {
  return enumValue(value, mapKey).toLowerCase()
}

export function formatDecisionType(value: unknown): string {
  const label = enumValue(value, 'matchDecisionType')
  if (!label) return '—'
  return label.replace(/([a-z])([A-Z])/g, '$1_$2').toUpperCase()
}

import { Link } from 'react-router-dom'
import type { ToolCallAudit } from '../api/types'

interface Props {
  audits: ToolCallAudit[]
  showRunLink?: boolean
}

function formatTime(ts: string) {
  return new Date(ts).toLocaleTimeString(undefined, {
    hour: '2-digit',
    minute: '2-digit',
    second: '2-digit',
  })
}

function truncateJson(json: string, max = 80) {
  if (json.length <= max) return json
  return `${json.slice(0, max)}…`
}

export function ToolAuditTable({ audits, showRunLink = true }: Props) {
  if (audits.length === 0) {
    return <p className="empty-state">No tool calls recorded.</p>
  }

  return (
    <div className="table-wrap">
      <table className="data-table data-table--compact">
        <thead>
          <tr>
            <th>Time</th>
            <th>Tool</th>
            <th>Method</th>
            <th>Input</th>
            <th>Output</th>
            <th>Reason</th>
            <th>ms</th>
            {showRunLink && <th>Run</th>}
          </tr>
        </thead>
        <tbody>
          {audits.map((a) => (
            <tr key={a.id}>
              <td className="mono">{formatTime(a.timestamp)}</td>
              <td>{a.toolName}</td>
              <td className="mono">{a.method}</td>
              <td className="json-cell" title={a.inputJson}>{truncateJson(a.inputJson)}</td>
              <td className="json-cell" title={a.outputJson}>{truncateJson(a.outputJson)}</td>
              <td>{a.reason}</td>
              <td className="mono">{a.durationMs}</td>
              {showRunLink && (
                <td>
                  <Link to={`/execution?runId=${a.workflowRunId}`} className="link-btn">
                    Open
                  </Link>
                </td>
              )}
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )
}

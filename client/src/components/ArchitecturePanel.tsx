const agentEngines = [
  'Context Gathering Engine',
  'Decision Engine',
  'Action Engine',
  'Audit Logger',
  'Escalation Engine',
]

const tools = ['Invoice Tool', 'Email Tool', 'ERP Tool', 'Customer Tool']

export function ArchitecturePanel() {
  return (
    <section className="panel arch-panel">
      <h2>Architecture</h2>

      <div className="arch-tree">
        <div className="arch-node">
          <strong>Agent</strong>
          <ul>
            {agentEngines.map((item) => (
              <li key={item}>{item}</li>
            ))}
          </ul>
        </div>

        <div className="arch-node">
          <strong>Tools</strong>
          <ul>
            {tools.map((item) => (
              <li key={item}>{item}</li>
            ))}
          </ul>
        </div>

        <div className="arch-node">
          <strong>Workflows</strong>
          <ul>
            <li>Reconciliation Workflow</li>
          </ul>
        </div>
      </div>
    </section>
  )
}

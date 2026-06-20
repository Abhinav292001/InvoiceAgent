import { NavLink, Outlet } from 'react-router-dom'

const navItems = [
  { to: '/', label: 'Payments Queue', end: true },
  { to: '/execution', label: 'Agent Execution' },
  { to: '/audit', label: 'Audit Trail' },
  { to: '/review', label: 'Human Review' },
]

export function DashboardLayout() {
  return (
    <div className="dashboard">
      <aside className="sidebar">
        <div className="sidebar-brand">
          <p className="eyebrow">AgentLearn</p>
          <h1>Enterprise AR Agent</h1>
        </div>
        <nav className="sidebar-nav">
          {navItems.map((item) => (
            <NavLink
              key={item.to}
              to={item.to}
              end={item.end}
              className={({ isActive }) => `nav-link ${isActive ? 'nav-link--active' : ''}`}
            >
              {item.label}
            </NavLink>
          ))}
        </nav>
        <div className="sidebar-footer">
          <span className="meta-chip">.NET 8</span>
          <span className="meta-chip">Gemini Agent</span>
        </div>
      </aside>
      <div className="dashboard-main">
        <Outlet />
      </div>
    </div>
  )
}

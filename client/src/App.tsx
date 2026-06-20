import { Navigate, Route, Routes } from 'react-router-dom'
import { DashboardLayout } from './layouts/DashboardLayout'
import { AgentExecutionPage } from './pages/AgentExecutionPage'
import { AuditTrailPage } from './pages/AuditTrailPage'
import { HumanReviewQueuePage } from './pages/HumanReviewQueuePage'
import { PaymentsQueuePage } from './pages/PaymentsQueuePage'
import './App.css'

function App() {
  return (
    <Routes>
      <Route element={<DashboardLayout />}>
        <Route index element={<PaymentsQueuePage />} />
        <Route path="execution" element={<AgentExecutionPage />} />
        <Route path="audit" element={<AuditTrailPage />} />
        <Route path="review" element={<HumanReviewQueuePage />} />
        <Route path="*" element={<Navigate to="/" replace />} />
      </Route>
    </Routes>
  )
}

export default App

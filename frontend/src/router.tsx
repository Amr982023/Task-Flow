import { createBrowserRouter, Link } from 'react-router-dom'
import { ProtectedRoute } from '@/components/ProtectedRoute'
import { AppShell } from '@/components/layout/AppShell'
import { ActivityPage } from '@/pages/ActivityPage'
import { DashboardPage } from '@/pages/DashboardPage'
import { ExtensionRequestsPage } from '@/pages/ExtensionRequestsPage'
import { LoginPage } from '@/pages/LoginPage'
import { MyTasksPage } from '@/pages/MyTasksPage'
import { NotificationsPage } from '@/pages/NotificationsPage'
import { ProjectDetailPage } from '@/pages/ProjectDetailPage'
import { ProjectsPage } from '@/pages/ProjectsPage'
import { ReportsPage } from '@/pages/ReportsPage'
import { TaskDetailPage } from '@/pages/TaskDetailPage'
import { UsersPage } from '@/pages/UsersPage'

function NotFound() {
  return (
    <div className="py-20">
      <h1>This page does not exist</h1>
      <p className="mt-2 text-ink-soft">The link may be old, or you may not have access to it.</p>
      <Link to="/" className="mt-4 inline-block text-brand hover:underline">Back to the overview</Link>
    </div>
  )
}

export const router = createBrowserRouter([
  { path: '/login', element: <LoginPage /> },
  {
    element: <ProtectedRoute />,
    children: [
      {
        element: <AppShell />,
        children: [
          { index: true, element: <DashboardPage /> },
          { path: 'my-tasks', element: <MyTasksPage /> },
          { path: 'projects', element: <ProjectsPage /> },
          { path: 'projects/:id', element: <ProjectDetailPage /> },
          { path: 'tasks/:id', element: <TaskDetailPage /> },
          { path: 'notifications', element: <NotificationsPage /> },
          {
            element: <ProtectedRoute adminOnly />,
            children: [
              { path: 'users', element: <UsersPage /> },
              { path: 'extension-requests', element: <ExtensionRequestsPage /> },
              { path: 'reports', element: <ReportsPage /> },
              { path: 'activity', element: <ActivityPage /> },
            ],
          },
          { path: '*', element: <NotFound /> },
        ],
      },
    ],
  },
])

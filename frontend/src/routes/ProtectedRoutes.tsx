import type { ReactNode } from 'react'
import { Navigate, Outlet } from 'react-router-dom'
import { useAuth } from '../auth/AuthContext'

function AuthenticationCheck() {
  return (
    <main className="flex min-h-screen items-center justify-center bg-[#07111f] px-4 text-sm text-slate-400" role="status">
      Comprobando la sesión…
    </main>
  )
}

export function RequireAdministrator() {
  const { status, user } = useAuth()

  if (status === 'checking') return <AuthenticationCheck />
  if (status !== 'authenticated' || user?.role !== 'Administrador') {
    return <Navigate replace to="/login" />
  }

  return <Outlet />
}

export function AnonymousOnlyRoute({ children }: { children: ReactNode }) {
  const { status } = useAuth()

  if (status === 'checking') return <AuthenticationCheck />
  if (status === 'authenticated') return <Navigate replace to="/" />

  return children
}
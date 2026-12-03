import { LogOut } from 'lucide-react'
import { Outlet } from 'react-router-dom'
import { useAuth } from '../auth/AuthContext'

export function SimulationLayout() {
  const { logout, user } = useAuth()
  return (
    <div className="h-screen bg-[#07111f] text-slate-100 md:h-dvh">
      <header className="flex min-h-16 items-center justify-between gap-4 border-b border-white/10 bg-[#0a1524] px-4 sm:px-6">
        <p className="text-sm font-semibold text-white">Distribucion <span className="font-normal text-slate-400">· Simulación de reparto</span></p>
        <button className="flex items-center gap-2 rounded-lg border border-white/10 px-3 py-2 text-xs text-slate-300 hover:bg-white/5" onClick={() => void logout()} type="button">
          <span className="hidden sm:inline">{user?.displayName ?? 'Administrador'}</span><LogOut size={15} /> Cerrar sesión
        </button>
      </header>
      <main className="h-[calc(100vh-4rem)] w-full p-3 sm:p-4 md:h-[calc(100dvh-4rem)] md:p-5"><Outlet /></main>
    </div>
  )
}

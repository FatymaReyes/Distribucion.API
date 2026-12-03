import { useState } from 'react'
import type { FormEvent } from 'react'
import { Boxes, LoaderCircle, LockKeyhole } from 'lucide-react'
import { AuthenticationApiError } from '../services/authService'
import { useAuth } from '../auth/AuthContext'

function getLoginErrorMessage(error: unknown): string {
  if (!(error instanceof AuthenticationApiError)) {
    return 'No fue posible iniciar sesión. Inténtalo nuevamente.'
  }

  if (error.status === 401) return 'El usuario o la contraseña no son correctos.'
  if (error.status === 403) {
    return error.logoutFailed
      ? 'Esta cuenta no puede acceder al panel y no se pudo confirmar el cierre de sesión en el servidor.'
      : 'Esta cuenta no tiene permisos de Administrador para acceder al panel.'
  }
  if (error.status === 429) return 'Se realizaron demasiados intentos. Espera un momento antes de volver a intentarlo.'
  if (error.status === 0) return 'No se pudo conectar con el servicio de autenticación. Comprueba que la API esté disponible.'
  return 'No fue posible iniciar sesión. Inténtalo nuevamente.'
}

export function LoginPage() {
  const { login, notice } = useAuth()
  const [userName, setUserName] = useState('')
  const [password, setPassword] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [submitting, setSubmitting] = useState(false)

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setError(null)
    setSubmitting(true)
    try {
      await login(userName.trim(), password)
    } catch (loginError) {
      setError(getLoginErrorMessage(loginError))
    } finally {
      setSubmitting(false)
    }
  }

  return (
    <main className="flex min-h-screen items-center justify-center bg-[#07111f] px-4 py-10 text-left text-slate-100 sm:px-6">
      <section aria-labelledby="login-title" className="w-full max-w-[420px] rounded-3xl border border-white/[0.08] bg-[#0a1524] p-6 shadow-2xl shadow-black/30 sm:p-9">
        <div className="mb-8 flex items-center gap-3">
          <span className="flex size-11 items-center justify-center rounded-xl bg-gradient-to-br from-cyan-300 to-blue-500 text-slate-950">
            <Boxes size={22} strokeWidth={2.2} />
          </span>
          <div>
            <p className="text-[15px] font-semibold tracking-wide text-white">Distribucion</p>
            <p className="mt-0.5 text-[10px] font-medium uppercase tracking-[0.18em] text-slate-500">Simulador de reparto</p>
          </div>
        </div>

        <div className="mb-7">
          <h1 className="m-0 text-2xl font-semibold tracking-tight text-white" id="login-title">Iniciar sesión</h1>
          <p className="mt-2 text-sm leading-relaxed text-slate-400">Acceso exclusivo para cuentas administrativas autorizadas del simulador.</p>
        </div>

        {notice && (
          <p className="mb-4 rounded-xl border border-amber-300/15 bg-amber-300/[0.06] px-3 py-2.5 text-xs leading-relaxed text-amber-100" role="status">
            {notice}
          </p>
        )}
        {error && (
          <p className="mb-4 rounded-xl border border-rose-300/15 bg-rose-300/[0.06] px-3 py-2.5 text-xs leading-relaxed text-rose-200" role="alert">
            {error}
          </p>
        )}

        <form className="space-y-5" onSubmit={(event) => void handleSubmit(event)}>
          <label className="block">
            <span className="mb-2 block text-xs font-medium text-slate-300">Correo o nombre de usuario</span>
            <input
              autoComplete="username"
              className="h-11 w-full rounded-xl border border-white/[0.09] bg-[#07111f] px-3.5 text-sm text-slate-100 outline-none transition placeholder:text-slate-600 focus:border-cyan-300/40 focus:ring-2 focus:ring-cyan-300/10"
              maxLength={256}
              onChange={(event) => setUserName(event.target.value)}
              placeholder="Usuario registrado"
              required
              type="text"
              value={userName}
            />
          </label>

          <label className="block">
            <span className="mb-2 block text-xs font-medium text-slate-300">Contraseña</span>
            <input
              autoComplete="current-password"
              className="h-11 w-full rounded-xl border border-white/[0.09] bg-[#07111f] px-3.5 text-sm text-slate-100 outline-none transition placeholder:text-slate-600 focus:border-cyan-300/40 focus:ring-2 focus:ring-cyan-300/10"
              maxLength={1024}
              onChange={(event) => setPassword(event.target.value)}
              placeholder="Tu contraseña"
              required
              type="password"
              value={password}
            />
          </label>

          <button
            className="flex h-11 w-full items-center justify-center gap-2 rounded-xl bg-cyan-300 px-4 text-sm font-semibold text-slate-950 transition hover:bg-cyan-200 disabled:cursor-not-allowed disabled:opacity-60"
            disabled={submitting}
            type="submit"
          >
            {submitting ? <LoaderCircle className="animate-spin" size={17} /> : <LockKeyhole size={16} />}
            {submitting ? 'Validando…' : 'Ingresar'}
          </button>
        </form>
      </section>
    </main>
  )
}
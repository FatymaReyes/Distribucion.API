import { useCallback, useEffect, useMemo, useState } from 'react'
import type { ReactNode } from 'react'
import { getRefreshToken, clearAuthenticationTokens, sessionExpiredEvent } from '../services/authTokenStorage'
import { getAuthenticatedUser, login as authenticate, logout as endSession, refreshSession } from '../services/authService'
import type { AuthenticatedUser } from '../types/auth'
import { AuthContext } from './AuthContext'

type AuthenticationStatus = 'checking' | 'authenticated' | 'unauthenticated'

interface AuthenticationState {
  status: AuthenticationStatus
  user: AuthenticatedUser | null
  notice: string | null
}

export interface AuthContextValue extends AuthenticationState {
  login: (userName: string, password: string) => Promise<void>
  logout: () => Promise<void>
}

export function AuthProvider({ children }: { children: ReactNode }) {
  const [state, setState] = useState<AuthenticationState>({
    status: 'checking',
    user: null,
    notice: null,
  })

  useEffect(() => {
    let active = true
    const handleSessionExpired = () => {
      if (active) {
        setState({
          status: 'unauthenticated',
          user: null,
          notice: 'Tu sesión expiró. Inicia sesión nuevamente.',
        })
      }
    }

    window.addEventListener(sessionExpiredEvent, handleSessionExpired)

    async function restoreSession() {
      if (!getRefreshToken()) {
        clearAuthenticationTokens()
        if (active) setState({ status: 'unauthenticated', user: null, notice: null })
        return
      }

      const tokens = await refreshSession()
      if (!active) return

      const user = tokens ? getAuthenticatedUser(tokens.accessToken) : null
      setState({
        status: user ? 'authenticated' : 'unauthenticated',
        user,
        notice: user ? null : 'No fue posible renovar la sesión. Inicia sesión nuevamente.',
      })
    }

    void restoreSession()

    return () => {
      active = false
      window.removeEventListener(sessionExpiredEvent, handleSessionExpired)
    }
  }, [])

  const login = useCallback(async (userName: string, password: string) => {
    const user = await authenticate(userName, password)
    setState({ status: 'authenticated', user, notice: null })
  }, [])

  const logout = useCallback(async () => {
    let notice: string | null = null
    try {
      await endSession()
    } catch {
      notice = 'Se cerró la sesión local, pero no se pudo confirmar la revocación en el servidor.'
    }
    setState({ status: 'unauthenticated', user: null, notice })
  }, [])

  const value = useMemo(() => ({ ...state, login, logout }), [state, login, logout])

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}

import type { AuthenticationTokensResponse } from '../types/auth'

const accessTokenKey = 'distribucion.accessToken'
const refreshTokenKey = 'distribucion.refreshToken'
const accessTokenExpiresAtKey = 'distribucion.accessTokenExpiresAtUtc'
const refreshTokenExpiresAtKey = 'distribucion.refreshTokenExpiresAtUtc'

export const sessionExpiredEvent = 'distribucion:session-expired'

export function getAccessToken(): string | null {
  if (typeof window === 'undefined') {
    return null
  }

  return window.sessionStorage.getItem(accessTokenKey)
}

export function setAccessToken(accessToken: string): void {
  const token = accessToken.trim()
  if (!token) {
    throw new TypeError('El token de acceso no puede estar vacío.')
  }

  window.sessionStorage.setItem(accessTokenKey, token)
}

export function clearAccessToken(): void {
  window.sessionStorage.removeItem(accessTokenKey)
}

export function getRefreshToken(): string | null {
  if (typeof window === 'undefined') {
    return null
  }

  return window.sessionStorage.getItem(refreshTokenKey)
}

export function getAccessTokenExpiresAtUtc(): number | null {
  if (typeof window === 'undefined') {
    return null
  }

  const value = window.sessionStorage.getItem(accessTokenExpiresAtKey)
  if (!value) return null

  const timestamp = Date.parse(value)
  return Number.isNaN(timestamp) ? null : timestamp
}

export function setAuthenticationTokens(tokens: AuthenticationTokensResponse): void {
  window.sessionStorage.setItem(accessTokenKey, tokens.accessToken)
  window.sessionStorage.setItem(refreshTokenKey, tokens.refreshToken)
  window.sessionStorage.setItem(accessTokenExpiresAtKey, tokens.accessTokenExpiresAtUtc)
  window.sessionStorage.setItem(refreshTokenExpiresAtKey, tokens.refreshTokenExpiresAtUtc)
}

export function clearAuthenticationTokens(): void {
  if (typeof window === 'undefined') return

  window.sessionStorage.removeItem(accessTokenKey)
  window.sessionStorage.removeItem(refreshTokenKey)
  window.sessionStorage.removeItem(accessTokenExpiresAtKey)
  window.sessionStorage.removeItem(refreshTokenExpiresAtKey)
}

export function notifySessionExpired(): void {
  if (typeof window !== 'undefined') {
    window.dispatchEvent(new Event(sessionExpiredEvent))
  }
}

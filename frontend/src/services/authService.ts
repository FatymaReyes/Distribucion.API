import { apiConfig } from './apiConfig'
import {
  clearAuthenticationTokens,
  getAccessToken,
  getAccessTokenExpiresAtUtc,
  getRefreshToken,
  notifySessionExpired,
  setAuthenticationTokens,
} from './authTokenStorage'
import type { AuthenticatedUser, AuthenticationTokensResponse } from '../types/auth'

const refreshBeforeExpiryMilliseconds = 60_000

export class AuthenticationApiError extends Error {
  public readonly status: number
  public readonly logoutFailed: boolean

  constructor(status: number, logoutFailed = false) {
    super('La solicitud de autenticación no se pudo completar.')
    this.name = 'AuthenticationApiError'
    this.status = status
    this.logoutFailed = logoutFailed
  }
}

function isAuthenticationTokensResponse(value: unknown): value is AuthenticationTokensResponse {
  if (typeof value !== 'object' || value === null) return false

  const tokens = value as Record<string, unknown>
  return typeof tokens.accessToken === 'string'
    && tokens.accessToken.length > 0
    && typeof tokens.refreshToken === 'string'
    && tokens.refreshToken.length > 0
    && typeof tokens.accessTokenExpiresAtUtc === 'string'
    && !Number.isNaN(Date.parse(tokens.accessTokenExpiresAtUtc))
    && typeof tokens.refreshTokenExpiresAtUtc === 'string'
    && !Number.isNaN(Date.parse(tokens.refreshTokenExpiresAtUtc))
}

let refreshInProgress: Promise<AuthenticationTokensResponse | null> | null = null

function authEndpointUrl(endpoint: 'login' | 'refresh' | 'logout') {
  const baseUrl = apiConfig.baseUrl.replace(/\/+$/, '')
  return `${baseUrl}/auth/${endpoint}`
}

async function postJson<T>(endpoint: 'login' | 'refresh' | 'logout', body: unknown): Promise<T> {
  let response: Response
  try {
    response = await fetch(authEndpointUrl(endpoint), {
      method: 'POST',
      headers: {
        Accept: 'application/json',
        'Content-Type': 'application/json',
      },
      body: JSON.stringify(body),
    })
  } catch {
    throw new AuthenticationApiError(0)
  }

  if (response.status !== 200) {
    throw new AuthenticationApiError(response.status)
  }

  try {
    return await response.json() as T
  } catch {
    throw new AuthenticationApiError(response.status)
  }
}

async function postLogout(refreshToken: string): Promise<void> {
  let response: Response
  try {
    response = await fetch(authEndpointUrl('logout'), {
      method: 'POST',
      headers: {
        Accept: 'application/json',
        'Content-Type': 'application/json',
      },
      body: JSON.stringify({ refreshToken }),
    })
  } catch {
    throw new AuthenticationApiError(0)
  }

  if (response.status !== 204) {
    throw new AuthenticationApiError(response.status)
  }
}

function readJwtPayload(accessToken: string): Record<string, unknown> | null {
  const payload = accessToken.split('.')[1]
  if (!payload) return null

  try {
    const base64 = payload.replace(/-/g, '+').replace(/_/g, '/')
    const decoded = atob(base64.padEnd(Math.ceil(base64.length / 4) * 4, '='))
    const bytes = Uint8Array.from(decoded, (character) => character.charCodeAt(0))
    const parsed: unknown = JSON.parse(new TextDecoder().decode(bytes))
    return typeof parsed === 'object' && parsed !== null && !Array.isArray(parsed)
      ? parsed as Record<string, unknown>
      : null
  } catch {
    return null
  }
}

export function getAuthenticatedUser(accessToken: string): AuthenticatedUser | null {
  const claims = readJwtPayload(accessToken)
  if (!claims || typeof claims.sub !== 'string' || !claims.sub || claims.role !== 'Administrador') {
    return null
  }

  if (typeof claims.exp !== 'number' || claims.exp <= Math.floor(Date.now() / 1000)) {
    return null
  }

  const displayName = [claims.name, claims.email, claims.preferred_username]
    .find((value): value is string => typeof value === 'string' && value.trim().length > 0)

  return {
    subject: claims.sub,
    role: 'Administrador',
    displayName: displayName ?? claims.sub,
  }
}

export async function login(userName: string, password: string): Promise<AuthenticatedUser> {
  const response = await postJson<unknown>('login', { userName, password })
  if (!isAuthenticationTokensResponse(response)) {
    throw new AuthenticationApiError(0)
  }

  const tokens = response
  const user = getAuthenticatedUser(tokens.accessToken)
  if (!user) {
    let logoutFailed = false
    try {
      await postLogout(tokens.refreshToken)
    } catch {
      logoutFailed = true
    }
    throw new AuthenticationApiError(403, logoutFailed)
  }

  setAuthenticationTokens(tokens)
  return user
}

export function refreshSession(): Promise<AuthenticationTokensResponse | null> {
  if (refreshInProgress) return refreshInProgress

  const refreshToken = getRefreshToken()
  if (!refreshToken) {
    clearAuthenticationTokens()
    notifySessionExpired()
    return Promise.resolve(null)
  }

  refreshInProgress = refreshExistingSession(refreshToken).finally(() => {
    refreshInProgress = null
  })
  return refreshInProgress
}

async function refreshExistingSession(refreshToken: string): Promise<AuthenticationTokensResponse | null> {
  try {
    const response = await postJson<unknown>('refresh', { refreshToken })
    if (!isAuthenticationTokensResponse(response)) {
      throw new AuthenticationApiError(0)
    }

    const tokens = response
    if (!getAuthenticatedUser(tokens.accessToken)) {
      throw new AuthenticationApiError(401)
    }

    setAuthenticationTokens(tokens)
    return tokens
  } catch {
    clearAuthenticationTokens()
    notifySessionExpired()
    return null
  }
}

export async function getAccessTokenForRequest(): Promise<string | null> {
  const accessToken = getAccessToken()
  if (!accessToken) return null

  const expiresAt = getAccessTokenExpiresAtUtc()
  if (expiresAt !== null && expiresAt - Date.now() <= refreshBeforeExpiryMilliseconds) {
    const tokens = await refreshSession()
    return tokens?.accessToken ?? null
  }

  return accessToken
}

export async function logout(): Promise<void> {
  const refreshToken = getRefreshToken()
  try {
    if (refreshToken) {
      await postLogout(refreshToken)
    }
  } finally {
    clearAuthenticationTokens()
  }
}
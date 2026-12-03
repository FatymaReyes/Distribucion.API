import { apiConfig } from './apiConfig'
import { getAccessToken, getRefreshToken, clearAuthenticationTokens, notifySessionExpired } from './authTokenStorage'
import { getAccessTokenForRequest, refreshSession } from './authService'

export class ApiError extends Error {
  public readonly status: number

  constructor(message: string, status: number) {
    super(message)
    this.name = 'ApiError'
    this.status = status
  }
}

interface ValidationProblem {
  title?: string
  detail?: string
  errors?: Record<string, string[]>
}

function getValidationMessage(problem: ValidationProblem): string | undefined {
  const messages = Object.entries(problem.errors ?? {})
    .flatMap(([field, errors]) => errors.map((message) => `${field}: ${message}`))

  return messages.length > 0 ? messages.join(' ') : undefined
}

async function toApiError(response: Response): Promise<ApiError> {
  if (response.status >= 500) {
    return new ApiError('La API no pudo completar la solicitud. Inténtalo más tarde.', response.status)
  }

  if (response.status === 404) {
    return new ApiError('El registro solicitado ya no existe o no está disponible.', response.status)
  }

  if (response.status === 401) {
    return new ApiError('La sesión expiró o ya no es válida.', response.status)
  }

  if (response.status === 403) {
    return new ApiError('La sesión actual no tiene permiso para consultar este recurso.', response.status)
  }

  if (response.status === 409) {
    try {
      const problem = await response.json() as ValidationProblem
      return new ApiError(problem.detail || problem.title || 'La operación entra en conflicto con el estado actual del recurso.', response.status)
    } catch {
      return new ApiError('La operación entra en conflicto con el estado actual del recurso.', response.status)
    }
  }

  if (response.status === 429) {
    return new ApiError('Se recibieron demasiadas solicitudes. Inténtalo de nuevo en unos momentos.', response.status)
  }

  if (response.status === 400) {
    try {
      const problem = await response.json() as ValidationProblem
      const details = getValidationMessage(problem)
      const message = details || problem.detail || problem.title
      if (message) {
        return new ApiError(message, response.status)
      }
    } catch {
      return new ApiError('Revisa los datos ingresados e inténtalo de nuevo.', response.status)
    }

    return new ApiError('Revisa los datos ingresados e inténtalo de nuevo.', response.status)
  }

  return new ApiError('No se pudo completar la solicitud. Inténtalo de nuevo.', response.status)
}

async function sendRequest(path: string, options: RequestInit = {}, allowRefresh = true): Promise<Response> {
  const baseUrl = apiConfig.baseUrl.replace(/\/+$/, '')
  const resourcePath = path.replace(/^\/+/, '')
  const headers = new Headers(options.headers)
  headers.set('Accept', 'application/json')
  if (options.body && !headers.has('Content-Type')) {
    headers.set('Content-Type', 'application/json')
  }
  const accessToken = await getAccessTokenForRequest()
  if (accessToken && !headers.has('Authorization')) {
    headers.set('Authorization', `Bearer ${accessToken}`)
  }

  let response: Response
  try {
    response = await fetch(`${baseUrl}/${resourcePath}`, { ...options, headers })
  } catch (error) {
    if (error instanceof Error && error.name === 'AbortError') {
      throw error
    }
    throw new ApiError('No fue posible conectar con la API. Comprueba que esté disponible.', 0)
  }

  if (response.status === 401 && allowRefresh && getRefreshToken()) {
    const tokens = await refreshSession()
    if (tokens) {
      return sendRequest(path, options, false)
    }
  }

  if (response.status === 401 && (getAccessToken() || getRefreshToken())) {
    clearAuthenticationTokens()
    notifySessionExpired()
  }

  if (!response.ok) {
    throw await toApiError(response)
  }

  return response
}

export async function apiRequest<T>(path: string, options: RequestInit = {}, expectedStatus = 200): Promise<T> {
  const response = await sendRequest(path, options)
  if (response.status !== expectedStatus) {
    throw new ApiError('La API devolvió una respuesta inesperada.', response.status)
  }
  try {
    return await response.json() as T
  } catch {
    throw new ApiError('La API devolvió una respuesta inesperada.', response.status)
  }
}

export async function apiRequestNoContent(path: string, options: RequestInit): Promise<void> {
  const response = await sendRequest(path, options)
  if (response.status !== 204) {
    throw new ApiError('La API devolvió una respuesta inesperada.', response.status)
  }
}

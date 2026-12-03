export interface AuthenticationTokensResponse {
  accessToken: string
  accessTokenExpiresAtUtc: string
  refreshToken: string
  refreshTokenExpiresAtUtc: string
}

export interface AuthenticatedUser {
  subject: string
  role: 'Administrador'
  displayName: string
}
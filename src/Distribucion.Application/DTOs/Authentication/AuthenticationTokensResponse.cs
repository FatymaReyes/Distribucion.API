namespace Distribucion.Application.DTOs.Authentication;

public sealed record AuthenticationTokensResponse(
    string AccessToken,
    DateTimeOffset AccessTokenExpiresAtUtc,
    string RefreshToken,
    DateTimeOffset RefreshTokenExpiresAtUtc);
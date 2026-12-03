namespace Distribucion.Application.DTOs.Authentication;

public sealed record IssuedAccessToken(string Token, DateTimeOffset ExpiresAtUtc);
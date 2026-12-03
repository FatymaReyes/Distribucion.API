namespace Distribucion.Application.DTOs.Authentication;

public sealed record ValidatedIdentityAccount(string UserId, string Role, int? ConductorId);
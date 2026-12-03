using Distribucion.Application.DTOs.Authentication;

namespace Distribucion.Application.Interfaces;

public interface IJwtAccessTokenIssuer
{
    IssuedAccessToken Issue(ValidatedIdentityAccount account, Guid familyId, DateTimeOffset issuedAtUtc);
}
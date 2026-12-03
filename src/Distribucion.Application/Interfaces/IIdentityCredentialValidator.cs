using Distribucion.Application.DTOs.Authentication;

namespace Distribucion.Application.Interfaces;

public interface IIdentityCredentialValidator
{
    Task<ValidatedIdentityAccount?> ValidateAsync(
        string username,
        string password,
        CancellationToken cancellationToken);
}
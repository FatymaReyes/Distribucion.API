using Distribucion.Application.DTOs.Authentication;

namespace Distribucion.Application.Interfaces;

public interface IAuthenticationService
{
    Task<AuthenticationTokensResponse?> LoginAsync(LoginRequest request, CancellationToken cancellationToken);
    Task<AuthenticationTokensResponse?> RefreshAsync(RefreshRequest request, CancellationToken cancellationToken);
    Task LogoutAsync(LogoutRequest request, CancellationToken cancellationToken);
}
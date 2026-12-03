using System.Security.Claims;

namespace Distribucion.Application.Interfaces;

public interface IJwtSessionValidator
{
    Task<bool> IsValidAsync(ClaimsPrincipal principal, CancellationToken cancellationToken);
}
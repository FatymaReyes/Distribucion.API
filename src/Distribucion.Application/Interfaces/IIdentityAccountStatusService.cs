namespace Distribucion.Application.Interfaces;

public interface IIdentityAccountStatusService
{
    Task<bool> SetActiveAsync(string userId, bool active, CancellationToken cancellationToken);
}
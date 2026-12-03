namespace Distribucion.Application.Interfaces;

public interface IAuthenticationSessionRevocationNotifier
{
    Task RevokeFamilyAsync(Guid familyId, CancellationToken cancellationToken);
}

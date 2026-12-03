namespace Distribucion.Application.Interfaces;

public interface IIdentityAccountProvisioningService
{
    Task CrearCuentaConductorAsync(
        int conductorId,
        string nombreUsuario,
        string password,
        CancellationToken cancellationToken);

    Task CrearCuentaAdministradorAsync(
        string nombreUsuario,
        string password,
        CancellationToken cancellationToken);
}

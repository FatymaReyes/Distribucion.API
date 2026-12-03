namespace Distribucion.Application.Interfaces;

public interface ISeguimientoGpsAccessService
{
    Task<bool> PuedeAccederAsync(
        int asignacionId,
        bool esAdministrador,
        int? conductorId,
        CancellationToken cancellationToken);
}

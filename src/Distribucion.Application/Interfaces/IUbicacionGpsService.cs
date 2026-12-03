using Distribucion.Application.DTOs.Seguimiento;

namespace Distribucion.Application.Interfaces;

public interface IUbicacionGpsService
{
    Task<RegistroUbicacionGpsResultado> RegistrarAsync(
        int conductorId,
        RegistrarUbicacionGpsDto solicitud,
        CancellationToken cancellationToken);
}

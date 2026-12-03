using Distribucion.Application.DTOs.Conductores;

namespace Distribucion.Application.Interfaces;

public interface IConductorService
{
    Task<ConductorDto> CrearAsync(CrearConductorDto solicitud, CancellationToken cancellationToken);
    Task<IReadOnlyList<ConductorDto>> ObtenerTodosAsync(CancellationToken cancellationToken);
    Task<ConductorDto?> ObtenerPorIdAsync(int id, CancellationToken cancellationToken);
    Task<bool> ActualizarAsync(int id, ActualizarConductorDto solicitud, CancellationToken cancellationToken);
    Task<bool> ActivarAsync(int id, CancellationToken cancellationToken);
    Task<bool> DesactivarAsync(int id, CancellationToken cancellationToken);
}
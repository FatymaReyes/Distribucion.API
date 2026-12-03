using Distribucion.Application.DTOs.Vehiculos;

namespace Distribucion.Application.Interfaces;

public interface IVehiculoService
{
    Task<VehiculoDto> CrearAsync(CrearVehiculoDto solicitud, CancellationToken cancellationToken);
    Task<IReadOnlyList<VehiculoDto>> ObtenerTodosAsync(CancellationToken cancellationToken);
    Task<VehiculoDto?> ObtenerPorIdAsync(int id, CancellationToken cancellationToken);
    Task<bool> ActualizarAsync(int id, ActualizarVehiculoDto solicitud, CancellationToken cancellationToken);
    Task<bool> ActivarAsync(int id, CancellationToken cancellationToken);
    Task<bool> DesactivarAsync(int id, CancellationToken cancellationToken);
}
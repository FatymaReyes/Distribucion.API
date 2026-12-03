using Distribucion.Application.DTOs.Asignaciones;
using Distribucion.Domain.Enums;

namespace Distribucion.Application.Interfaces;

public interface IAsignacionService
{
    Task<AsignacionDetalleDto> CrearAsync(CrearAsignacionDto solicitud, CancellationToken cancellationToken);
    Task<IReadOnlyList<AsignacionDto>> ObtenerTodasAsync(
        int? conductorId,
        EstadoAsignacion? estado,
        CancellationToken cancellationToken);
    Task<AsignacionDetalleDto?> ObtenerPorIdAsync(int id, CancellationToken cancellationToken);
    Task<bool> IniciarAsync(int id, CancellationToken cancellationToken);
    Task<bool> CompletarAsync(int id, CancellationToken cancellationToken);
    Task<bool> CancelarAsync(int id, string? comentario, CancellationToken cancellationToken);
}

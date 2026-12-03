using Distribucion.Application.DTOs.Rutas;

namespace Distribucion.Application.Interfaces;

public interface IRutaService
{
    Task<RutaDto> CrearAsync(CrearRutaDto solicitud, CancellationToken cancellationToken);
    Task<IReadOnlyList<RutaDto>> ObtenerTodasAsync(CancellationToken cancellationToken);
    Task<RutaDetalleDto?> ObtenerPorIdAsync(int id, CancellationToken cancellationToken);
    Task<bool> ActualizarAsync(int id, ActualizarRutaDto solicitud, CancellationToken cancellationToken);
    Task<bool> ActivarAsync(int id, CancellationToken cancellationToken);
    Task<bool> DesactivarAsync(int id, CancellationToken cancellationToken);
}
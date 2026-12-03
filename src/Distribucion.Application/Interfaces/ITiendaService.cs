using Distribucion.Application.DTOs.Tiendas;

namespace Distribucion.Application.Interfaces;

public interface ITiendaService
{
    Task<TiendaDto> CrearAsync(CrearTiendaDto solicitud, CancellationToken cancellationToken);
    Task<IReadOnlyList<TiendaDto>> ObtenerTodasAsync(CancellationToken cancellationToken);
    Task<TiendaDto?> ObtenerPorIdAsync(int id, CancellationToken cancellationToken);
    Task<bool> ActualizarAsync(int id, ActualizarTiendaDto solicitud, CancellationToken cancellationToken);
    Task<bool> ActivarAsync(int id, CancellationToken cancellationToken);
    Task<bool> DesactivarAsync(int id, CancellationToken cancellationToken);
}
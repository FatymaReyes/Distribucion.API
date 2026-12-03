using Distribucion.Domain.Entities;

namespace Distribucion.Application.Interfaces;

public interface ITiendaRepository
{
    Task<IReadOnlyList<Tienda>> ObtenerTodasAsync(CancellationToken cancellationToken);
    Task<Tienda?> ObtenerPorIdAsync(int id, CancellationToken cancellationToken);
    Task<Tienda?> ObtenerPorIdParaActualizarAsync(int id, CancellationToken cancellationToken);
    void Agregar(Tienda tienda);
    Task GuardarCambiosAsync(CancellationToken cancellationToken);
}
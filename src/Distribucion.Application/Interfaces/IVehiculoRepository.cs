using Distribucion.Domain.Entities;

namespace Distribucion.Application.Interfaces;

public interface IVehiculoRepository
{
    Task<IReadOnlyList<Vehiculo>> ObtenerTodosAsync(CancellationToken cancellationToken);
    Task<Vehiculo?> ObtenerPorIdAsync(int id, CancellationToken cancellationToken);
    Task<Vehiculo?> ObtenerPorIdParaActualizarAsync(int id, CancellationToken cancellationToken);
    void Agregar(Vehiculo vehiculo);
    Task GuardarCambiosAsync(CancellationToken cancellationToken);
}
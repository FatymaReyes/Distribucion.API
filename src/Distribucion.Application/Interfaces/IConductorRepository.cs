using Distribucion.Domain.Entities;

namespace Distribucion.Application.Interfaces;

public interface IConductorRepository
{
    Task<IReadOnlyList<Conductor>> ObtenerTodosAsync(CancellationToken cancellationToken);
    Task<Conductor?> ObtenerPorIdAsync(int id, CancellationToken cancellationToken);
    Task<Conductor?> ObtenerPorIdParaActualizarAsync(int id, CancellationToken cancellationToken);
    void Agregar(Conductor conductor);
    Task GuardarCambiosAsync(CancellationToken cancellationToken);
    Task<bool> DesactivarYRevocarSesionesAsync(int id, CancellationToken cancellationToken);
}
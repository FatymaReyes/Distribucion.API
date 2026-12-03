using Distribucion.Domain.Entities;

namespace Distribucion.Application.Interfaces;

public interface IVisitaRepository
{
    Task<IReadOnlyList<Visita>?> ObtenerPorAsignacionAsync(int asignacionId, CancellationToken cancellationToken);
    Task<Visita?> ObtenerPorIdAsync(int asignacionId, int visitaId, CancellationToken cancellationToken);
    Task<IAggregateWriteTransaction> IniciarTransaccionAsync(CancellationToken cancellationToken);
    Task<bool> BloquearAsignacionAsync(int asignacionId, CancellationToken cancellationToken);
    Task<Visita?> ObtenerParaActualizarAsync(int asignacionId, int visitaId, CancellationToken cancellationToken);
    Task GuardarCambiosAsync(CancellationToken cancellationToken);
}

using Distribucion.Domain.Entities;

namespace Distribucion.Application.Interfaces;

public interface IUbicacionGpsRepository
{
    Task<IAggregateWriteTransaction> IniciarTransaccionAsync(CancellationToken cancellationToken);
    Task<Asignacion?> BloquearAsignacionAsync(int asignacionId, CancellationToken cancellationToken);
    Task<UbicacionGps?> ObtenerPorIdentificadorAsync(
        int asignacionId,
        Guid identificadorPuntoDispositivo,
        CancellationToken cancellationToken);
    void Agregar(UbicacionGps ubicacion);
    Task GuardarCambiosAsync(CancellationToken cancellationToken);
}

using Distribucion.Domain.Entities;
using Distribucion.Domain.Enums;

namespace Distribucion.Application.Interfaces;

public interface IAsignacionRepository
{
    Task<IAggregateWriteTransaction> IniciarTransaccionAsync(CancellationToken cancellationToken);
    Task<bool> BloquearAsignacionAsync(int id, CancellationToken cancellationToken);
    Task<bool> BloquearVersionAsync(int id, CancellationToken cancellationToken);
    Task BloquearTiendasAsync(IReadOnlyCollection<int> tiendaIds, CancellationToken cancellationToken);
    Task<IReadOnlyList<ParadaRuta>> ObtenerTiendasReservadasAsync(IReadOnlyCollection<int> tiendaIds, CancellationToken cancellationToken);
    Task<IReadOnlyList<Asignacion>> ObtenerTodasAsync(
        int? conductorId,
        EstadoAsignacion? estado,
        CancellationToken cancellationToken);
    Task<Asignacion?> ObtenerPorIdAsync(int id, CancellationToken cancellationToken);
    Task<Asignacion?> ObtenerParaTransicionAsync(int id, CancellationToken cancellationToken);
    Task<VersionRuta?> ObtenerVersionParaCrearAsync(int versionRutaId, CancellationToken cancellationToken);
    Task<Conductor?> ObtenerConductorParaCrearAsync(int conductorId, CancellationToken cancellationToken);
    Task<Vehiculo?> ObtenerVehiculoParaCrearAsync(int vehiculoId, CancellationToken cancellationToken);
    Task<bool> ConductorTieneAsignacionActivaAsync(int conductorId, CancellationToken cancellationToken);
    Task<bool> VehiculoTieneAsignacionActivaAsync(int vehiculoId, CancellationToken cancellationToken);
    void Agregar(Asignacion asignacion);
    Task GuardarCambiosAsync(CancellationToken cancellationToken);
}

public interface IAggregateWriteTransaction : IAsyncDisposable
{
    Task CommitAsync(CancellationToken cancellationToken);
}

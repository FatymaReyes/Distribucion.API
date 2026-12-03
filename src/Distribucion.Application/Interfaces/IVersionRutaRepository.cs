using Distribucion.Domain.Entities;

namespace Distribucion.Application.Interfaces;

public interface IVersionRutaRepository
{
    Task<IAggregateWriteTransaction> IniciarTransaccionAsync(CancellationToken cancellationToken);
    Task<bool> BloquearVersionAsync(int id, CancellationToken cancellationToken);
    Task<Ruta?> ObtenerRutaParaCrearVersionAsync(int rutaId, CancellationToken cancellationToken);
    Task<Ruta?> ObtenerRutaConVersionesAsync(int rutaId, CancellationToken cancellationToken);
    Task<VersionRuta?> ObtenerVersionConParadasAsync(int rutaId, int versionRutaId, CancellationToken cancellationToken);
    Task<VersionRuta?> ObtenerVersionParaAgregarParadaAsync(int rutaId, int versionRutaId, CancellationToken cancellationToken);
    Task<Tienda?> ObtenerTiendaParaAgregarAsync(int tiendaId, CancellationToken cancellationToken);
    void AgregarVersion(VersionRuta version);
    void AgregarParada(ParadaRuta parada);
    Task GuardarCambiosAsync(CancellationToken cancellationToken);
}
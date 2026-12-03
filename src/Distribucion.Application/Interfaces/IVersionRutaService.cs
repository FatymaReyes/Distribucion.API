using Distribucion.Application.DTOs.Rutas;

namespace Distribucion.Application.Interfaces;

public interface IVersionRutaService
{
    Task<VersionRutaDto?> CrearAsync(int rutaId, CrearVersionRutaDto solicitud, CancellationToken cancellationToken);
    Task<IReadOnlyList<VersionRutaDto>?> ObtenerTodasAsync(int rutaId, CancellationToken cancellationToken);
    Task<VersionRutaDto?> ObtenerPorIdAsync(int rutaId, int versionRutaId, CancellationToken cancellationToken);
    Task<ParadaRutaDto?> AgregarParadaAsync(int rutaId, int versionRutaId, AgregarParadaRutaDto solicitud, CancellationToken cancellationToken);
    Task<IReadOnlyList<ParadaRutaDto>?> ObtenerParadasAsync(int rutaId, int versionRutaId, CancellationToken cancellationToken);
}
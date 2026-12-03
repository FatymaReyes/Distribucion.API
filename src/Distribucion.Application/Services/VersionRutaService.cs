using Distribucion.Application.DTOs.Rutas;
using Distribucion.Application.Exceptions;
using Distribucion.Application.Interfaces;
using Distribucion.Domain.Entities;

namespace Distribucion.Application.Services;

public sealed class VersionRutaService : IVersionRutaService
{
    private readonly IVersionRutaRepository _versionRutaRepository;

    public VersionRutaService(IVersionRutaRepository versionRutaRepository)
    {
        _versionRutaRepository = versionRutaRepository;
    }

    public async Task<VersionRutaDto?> CrearAsync(
        int rutaId,
        CrearVersionRutaDto solicitud,
        CancellationToken cancellationToken)
    {
        var ruta = await _versionRutaRepository.ObtenerRutaParaCrearVersionAsync(rutaId, cancellationToken);
        if (ruta is null)
        {
            return null;
        }

        if (ruta.Versiones.Any(version => version.NumeroVersion == solicitud.NumeroVersion))
        {
            throw new ResourceConflictException("El número de versión ya existe para esta ruta.");
        }

        var version = ruta.CrearVersion(solicitud.NumeroVersion, DateTimeOffset.UtcNow);
        _versionRutaRepository.AgregarVersion(version);
        await _versionRutaRepository.GuardarCambiosAsync(cancellationToken);
        return ConvertirADto(version, incluirParadas: true);
    }

    public async Task<IReadOnlyList<VersionRutaDto>?> ObtenerTodasAsync(int rutaId, CancellationToken cancellationToken)
    {
        var ruta = await _versionRutaRepository.ObtenerRutaConVersionesAsync(rutaId, cancellationToken);
        if (ruta is null)
        {
            return null;
        }

        return ruta.Versiones
            .OrderBy(version => version.NumeroVersion)
            .Select(version => ConvertirADto(version, incluirParadas: true))
            .ToArray();
    }

    public async Task<VersionRutaDto?> ObtenerPorIdAsync(
        int rutaId,
        int versionRutaId,
        CancellationToken cancellationToken)
    {
        var version = await _versionRutaRepository.ObtenerVersionConParadasAsync(rutaId, versionRutaId, cancellationToken);
        return version is null ? null : ConvertirADto(version, incluirParadas: true);
    }

    public async Task<ParadaRutaDto?> AgregarParadaAsync(
        int rutaId,
        int versionRutaId,
        AgregarParadaRutaDto solicitud,
        CancellationToken cancellationToken)
    {
        await using var transaction = await _versionRutaRepository.IniciarTransaccionAsync(cancellationToken);
        if (!await _versionRutaRepository.BloquearVersionAsync(versionRutaId, cancellationToken))
        {
            return null;
        }

        var version = await _versionRutaRepository.ObtenerVersionParaAgregarParadaAsync(
            rutaId,
            versionRutaId,
            cancellationToken);
        if (version is null)
        {
            return null;
        }

        if (version.Asignaciones.Count > 0)
        {
            throw new ResourceConflictException("No se pueden modificar las paradas de una versión que ya tiene asignaciones.");
        }

        if (version.Paradas.Any(parada => parada.Orden == solicitud.Orden))
        {
            throw new ResourceConflictException("El orden ya está ocupado en esta versión de ruta.");
        }

        var tienda = await _versionRutaRepository.ObtenerTiendaParaAgregarAsync(solicitud.TiendaId, cancellationToken);
        if (tienda is null)
        {
            throw new ResourceNotFoundException("No se encontró la tienda indicada.");
        }

        if (!tienda.Activa)
        {
            throw new ResourceConflictException("No se pueden agregar tiendas inactivas a una versión de ruta.");
        }

        if (version.Paradas.Any(parada => ReferenceEquals(parada.Tienda, tienda) ||
                                          (parada.TiendaId != 0 && parada.TiendaId == tienda.Id)))
        {
            throw new ResourceConflictException("La tienda ya existe en esta versión de ruta.");
        }

        var parada = version.AgregarParada(tienda, solicitud.Orden);
        _versionRutaRepository.AgregarParada(parada);
        await _versionRutaRepository.GuardarCambiosAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return ConvertirADto(parada);
    }

    public async Task<IReadOnlyList<ParadaRutaDto>?> ObtenerParadasAsync(
        int rutaId,
        int versionRutaId,
        CancellationToken cancellationToken)
    {
        var version = await _versionRutaRepository.ObtenerVersionConParadasAsync(rutaId, versionRutaId, cancellationToken);
        return version?.Paradas
            .OrderBy(parada => parada.Orden)
            .Select(ConvertirADto)
            .ToArray();
    }

    private static VersionRutaDto ConvertirADto(VersionRuta version, bool incluirParadas)
    {
        return new VersionRutaDto
        {
            Id = version.Id,
            NumeroVersion = version.NumeroVersion,
            FechaCreacionUtc = version.FechaCreacionUtc,
            Paradas = incluirParadas
                ? version.Paradas.OrderBy(parada => parada.Orden).Select(ConvertirADto).ToArray()
                : Array.Empty<ParadaRutaDto>()
        };
    }

    private static ParadaRutaDto ConvertirADto(ParadaRuta parada)
    {
        return new ParadaRutaDto
        {
            Id = parada.Id,
            TiendaId = parada.TiendaId,
            Orden = parada.Orden,
            NombreTiendaSnapshot = parada.NombreTiendaSnapshot,
            DireccionTiendaSnapshot = parada.DireccionTiendaSnapshot,
            LatitudTiendaSnapshot = parada.LatitudTiendaSnapshot,
            LongitudTiendaSnapshot = parada.LongitudTiendaSnapshot
        };
    }
}
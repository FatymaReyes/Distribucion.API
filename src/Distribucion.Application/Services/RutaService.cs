using Distribucion.Application.DTOs.Rutas;
using Distribucion.Application.Interfaces;
using Distribucion.Domain.Entities;

namespace Distribucion.Application.Services;

public sealed class RutaService : IRutaService
{
    private readonly IRutaRepository _rutaRepository;

    public RutaService(IRutaRepository rutaRepository)
    {
        _rutaRepository = rutaRepository;
    }

    public async Task<RutaDto> CrearAsync(CrearRutaDto solicitud, CancellationToken cancellationToken)
    {
        var ruta = Ruta.Crear(solicitud.Nombre);
        _rutaRepository.Agregar(ruta);
        await _rutaRepository.GuardarCambiosAsync(cancellationToken);
        return ConvertirADto(ruta);
    }

    public async Task<IReadOnlyList<RutaDto>> ObtenerTodasAsync(CancellationToken cancellationToken)
    {
        var rutas = await _rutaRepository.ObtenerTodasAsync(cancellationToken);
        return rutas.Select(ConvertirADto).ToArray();
    }

    public async Task<RutaDetalleDto?> ObtenerPorIdAsync(int id, CancellationToken cancellationToken)
    {
        var ruta = await _rutaRepository.ObtenerPorIdConHistorialAsync(id, cancellationToken);
        if (ruta is null)
        {
            return null;
        }

        return new RutaDetalleDto
        {
            Id = ruta.Id,
            Nombre = ruta.Nombre,
            FechaCreacion = ruta.FechaCreacion,
            Estado = ruta.Estado,
            Versiones = ruta.Versiones
                .OrderBy(version => version.NumeroVersion)
                .Select(version => new VersionRutaDto
                {
                    Id = version.Id,
                    NumeroVersion = version.NumeroVersion,
                    FechaCreacionUtc = version.FechaCreacionUtc,
                    Paradas = version.Paradas
                        .OrderBy(parada => parada.Orden)
                        .Select(parada => new ParadaRutaDto
                        {
                            Id = parada.Id,
                            TiendaId = parada.TiendaId,
                            Orden = parada.Orden,
                            NombreTiendaSnapshot = parada.NombreTiendaSnapshot,
                            DireccionTiendaSnapshot = parada.DireccionTiendaSnapshot,
                            LatitudTiendaSnapshot = parada.LatitudTiendaSnapshot,
                            LongitudTiendaSnapshot = parada.LongitudTiendaSnapshot
                        })
                        .ToArray()
                })
                .ToArray()
        };
    }

    public async Task<bool> ActualizarAsync(int id, ActualizarRutaDto solicitud, CancellationToken cancellationToken)
    {
        var ruta = await _rutaRepository.ObtenerPorIdParaActualizarAsync(id, cancellationToken);
        if (ruta is null)
        {
            return false;
        }

        ruta.ActualizarNombre(solicitud.Nombre);
        await _rutaRepository.GuardarCambiosAsync(cancellationToken);
        return true;
    }

    public async Task<bool> ActivarAsync(int id, CancellationToken cancellationToken)
    {
        var ruta = await _rutaRepository.ObtenerPorIdParaActualizarAsync(id, cancellationToken);
        if (ruta is null)
        {
            return false;
        }

        ruta.Activar();
        await _rutaRepository.GuardarCambiosAsync(cancellationToken);
        return true;
    }

    public async Task<bool> DesactivarAsync(int id, CancellationToken cancellationToken)
    {
        var ruta = await _rutaRepository.ObtenerPorIdParaActualizarAsync(id, cancellationToken);
        if (ruta is null)
        {
            return false;
        }

        ruta.Desactivar();
        await _rutaRepository.GuardarCambiosAsync(cancellationToken);
        return true;
    }

    private static RutaDto ConvertirADto(Ruta ruta)
    {
        return new RutaDto
        {
            Id = ruta.Id,
            Nombre = ruta.Nombre,
            FechaCreacion = ruta.FechaCreacion,
            Estado = ruta.Estado
        };
    }
}
using Distribucion.Application.DTOs.Asignaciones;
using Distribucion.Application.Exceptions;
using Distribucion.Application.Interfaces;
using Distribucion.Domain.Entities;
using Distribucion.Domain.Enums;

namespace Distribucion.Application.Services;

public sealed class AsignacionService : IAsignacionService
{
    private readonly IAsignacionRepository _asignacionRepository;

    public AsignacionService(IAsignacionRepository asignacionRepository)
    {
        _asignacionRepository = asignacionRepository;
    }

    public async Task<AsignacionDetalleDto> CrearAsync(
        CrearAsignacionDto solicitud,
        CancellationToken cancellationToken)
    {
        await using var transaction = await _asignacionRepository.IniciarTransaccionAsync(cancellationToken);
        if (!await _asignacionRepository.BloquearVersionAsync(solicitud.VersionRutaId, cancellationToken))
        {
            throw new ResourceNotFoundException("No se encontró la versión de ruta indicada.");
        }

        var version = await _asignacionRepository.ObtenerVersionParaCrearAsync(
            solicitud.VersionRutaId,
            cancellationToken);
        if (version is null)
        {
            throw new ResourceNotFoundException("No se encontró la versión de ruta indicada.");
        }

        var conductor = await _asignacionRepository.ObtenerConductorParaCrearAsync(
            solicitud.ConductorId,
            cancellationToken);
        if (conductor is null)
        {
            throw new ResourceNotFoundException("No se encontró el conductor indicado.");
        }

        var vehiculo = await _asignacionRepository.ObtenerVehiculoParaCrearAsync(
            solicitud.VehiculoId,
            cancellationToken);
        if (vehiculo is null)
        {
            throw new ResourceNotFoundException("No se encontró el vehículo indicado.");
        }

        if (!conductor.Activo)
        {
            throw new ResourceConflictException("No se puede asignar un conductor inactivo.");
        }

        if (!vehiculo.Activo)
        {
            throw new ResourceConflictException("No se puede asignar un vehículo inactivo.");
        }

        if (await _asignacionRepository.ConductorTieneAsignacionActivaAsync(conductor.Id, cancellationToken))
        {
            throw new ResourceConflictException("El conductor ya tiene una asignación pendiente o en curso.");
        }

        if (await _asignacionRepository.VehiculoTieneAsignacionActivaAsync(vehiculo.Id, cancellationToken))
        {
            throw new ResourceConflictException("El vehículo ya tiene una asignación pendiente o en curso.");
        }

        var tiendaIds = version.Paradas.Select(parada => parada.TiendaId).Distinct().OrderBy(id => id).ToArray();
        await _asignacionRepository.BloquearTiendasAsync(tiendaIds, cancellationToken);
        var reservadas = await _asignacionRepository.ObtenerTiendasReservadasAsync(tiendaIds, cancellationToken);
        if (reservadas.Count > 0)
        {
            var nombres = reservadas.Select(parada => $"{parada.NombreTiendaSnapshot} (ID {parada.TiendaId})").Distinct();
            throw new ResourceConflictException($"Las siguientes tiendas ya están reservadas: {string.Join(", ", nombres)}.");
        }

        Asignacion asignacion;
        try
        {
            asignacion = version.CrearAsignacion(conductor, vehiculo, DateTimeOffset.UtcNow);
        }
        catch (InvalidOperationException exception)
        {
            throw new ResourceConflictException(exception.Message, exception);
        }

        _asignacionRepository.Agregar(asignacion);
        await _asignacionRepository.GuardarCambiosAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return ConvertirADetalleDto(asignacion);
    }

    public async Task<IReadOnlyList<AsignacionDto>> ObtenerTodasAsync(
        int? conductorId,
        EstadoAsignacion? estado,
        CancellationToken cancellationToken)
    {
        var asignaciones = await _asignacionRepository.ObtenerTodasAsync(conductorId, estado, cancellationToken);
        return asignaciones.Select(ConvertirADto).ToArray();
    }

    public async Task<AsignacionDetalleDto?> ObtenerPorIdAsync(int id, CancellationToken cancellationToken)
    {
        var asignacion = await _asignacionRepository.ObtenerPorIdAsync(id, cancellationToken);
        return asignacion is null ? null : ConvertirADetalleDto(asignacion);
    }

    public Task<bool> IniciarAsync(int id, CancellationToken cancellationToken)
    {
        return EjecutarTransicionAsync(id, asignacion => asignacion.Iniciar(DateTimeOffset.UtcNow), cancellationToken);
    }

    public Task<bool> CompletarAsync(int id, CancellationToken cancellationToken)
    {
        return EjecutarTransicionConBloqueoAsync(
            id,
            asignacion => asignacion.Completar(DateTimeOffset.UtcNow),
            cancellationToken);
    }

    public Task<bool> CancelarAsync(int id, string? comentario, CancellationToken cancellationToken)
    {
        return EjecutarTransicionConBloqueoAsync(
            id,
            asignacion => asignacion.Cancelar(DateTimeOffset.UtcNow, comentario),
            cancellationToken);
    }

    private async Task<bool> EjecutarTransicionAsync(
        int id,
        Action<Asignacion> transicion,
        CancellationToken cancellationToken)
    {
        var asignacion = await _asignacionRepository.ObtenerParaTransicionAsync(id, cancellationToken);
        if (asignacion is null)
        {
            return false;
        }

        try
        {
            transicion(asignacion);
        }
        catch (InvalidOperationException exception)
        {
            throw new ResourceConflictException(exception.Message, exception);
        }

        await _asignacionRepository.GuardarCambiosAsync(cancellationToken);
        return true;
    }

    private async Task<bool> EjecutarTransicionConBloqueoAsync(
        int id,
        Action<Asignacion> transicion,
        CancellationToken cancellationToken)
    {
        await using var transaction = await _asignacionRepository.IniciarTransaccionAsync(cancellationToken);
        if (!await _asignacionRepository.BloquearAsignacionAsync(id, cancellationToken))
        {
            return false;
        }

        var asignacion = await _asignacionRepository.ObtenerParaTransicionAsync(id, cancellationToken);
        if (asignacion is null)
        {
            return false;
        }

        try
        {
            transicion(asignacion);
        }
        catch (InvalidOperationException exception)
        {
            throw new ResourceConflictException(exception.Message, exception);
        }

        await _asignacionRepository.GuardarCambiosAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    private static AsignacionDetalleDto ConvertirADetalleDto(Asignacion asignacion)
    {
        return new AsignacionDetalleDto
        {
            Asignacion = ConvertirADto(asignacion),
            Visitas = asignacion.Visitas
                .OrderBy(visita => visita.ParadaRuta.Orden)
                .Select(visita => new VisitaAsignacionDto
                {
                    Id = visita.Id,
                    ParadaRutaId = visita.ParadaRutaId,
                    TiendaId = visita.ParadaRuta.TiendaId,
                    Orden = visita.ParadaRuta.Orden,
                    NombreTiendaSnapshot = visita.ParadaRuta.NombreTiendaSnapshot,
                    DireccionTiendaSnapshot = visita.ParadaRuta.DireccionTiendaSnapshot,
                    LatitudTiendaSnapshot = visita.ParadaRuta.LatitudTiendaSnapshot,
                    LongitudTiendaSnapshot = visita.ParadaRuta.LongitudTiendaSnapshot,
                    Estado = visita.Estado,
                    FechaHoraLlegadaUtc = visita.FechaHoraLlegadaUtc,
                    FechaHoraFinalizacionUtc = visita.FechaHoraFinalizacionUtc,
                    Comentario = visita.Comentario
                })
                .ToArray()
        };
    }

    private static AsignacionDto ConvertirADto(Asignacion asignacion)
    {
        return new AsignacionDto
        {
            Id = asignacion.Id,
            ConductorId = asignacion.ConductorId,
            NombreConductor = asignacion.Conductor.Nombre,
            ApellidosConductor = asignacion.Conductor.Apellidos,
            VehiculoId = asignacion.VehiculoId,
            MarcaVehiculo = asignacion.Vehiculo.Marca,
            ModeloVehiculo = asignacion.Vehiculo.Modelo,
            PlacasVehiculo = asignacion.Vehiculo.Placas,
            VersionRutaId = asignacion.VersionRutaId,
            RutaId = asignacion.VersionRuta.RutaId,
            NombreRuta = asignacion.VersionRuta.Ruta.Nombre,
            NumeroVersion = asignacion.VersionRuta.NumeroVersion,
            FechaAsignacion = asignacion.FechaAsignacion,
            Estado = asignacion.Estado,
            FechaHoraInicioUtc = asignacion.FechaHoraInicioUtc,
            FechaHoraFinUtc = asignacion.FechaHoraFinUtc
        };
    }
}

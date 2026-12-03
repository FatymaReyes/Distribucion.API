using Distribucion.Application.DTOs.Seguimiento;
using Distribucion.Application.Exceptions;
using Distribucion.Application.Interfaces;
using Distribucion.Domain.Entities;
using Distribucion.Domain.Enums;

namespace Distribucion.Application.Services;

public sealed class UbicacionGpsService : IUbicacionGpsService
{
    private readonly IUbicacionGpsRepository _ubicacionRepository;
    private readonly TimeProvider _timeProvider;

    public UbicacionGpsService(IUbicacionGpsRepository ubicacionRepository, TimeProvider timeProvider)
    {
        _ubicacionRepository = ubicacionRepository;
        _timeProvider = timeProvider;
    }

    public async Task<RegistroUbicacionGpsResultado> RegistrarAsync(
        int conductorId,
        RegistrarUbicacionGpsDto solicitud,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(solicitud);
        if (conductorId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(conductorId));
        }

        var fechaCapturaUtc = solicitud.FechaCapturaUtc
            ?? throw new ArgumentException("La fecha de captura es obligatoria.", nameof(solicitud));

        await using var transaction = await _ubicacionRepository.IniciarTransaccionAsync(cancellationToken);
        var asignacion = await _ubicacionRepository.BloquearAsignacionAsync(
            solicitud.AsignacionId,
            cancellationToken);
        if (asignacion is null || asignacion.ConductorId != conductorId)
        {
            throw new ResourceNotFoundException("No se encontró la asignación indicada.");
        }

        if (asignacion.Estado != EstadoAsignacion.EnCurso)
        {
            throw new ResourceConflictException("Solo se pueden registrar ubicaciones para asignaciones en curso.");
        }

        var existente = await _ubicacionRepository.ObtenerPorIdentificadorAsync(
            solicitud.AsignacionId,
            solicitud.IdentificadorPuntoDispositivo,
            cancellationToken);
        if (existente is not null)
        {
            await transaction.CommitAsync(cancellationToken);
            return new RegistroUbicacionGpsResultado(ConvertirADto(existente), EsNuevo: false);
        }

        var ubicacion = UbicacionGps.Crear(
            asignacion,
            solicitud.IdentificadorPuntoDispositivo,
            solicitud.Latitud,
            solicitud.Longitud,
            solicitud.PrecisionMetros,
            solicitud.VelocidadMetrosPorSegundo,
            fechaCapturaUtc,
            _timeProvider.GetUtcNow());

        _ubicacionRepository.Agregar(ubicacion);
        await _ubicacionRepository.GuardarCambiosAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new RegistroUbicacionGpsResultado(ConvertirADto(ubicacion), EsNuevo: true);
    }

    private static UbicacionGpsDto ConvertirADto(UbicacionGps ubicacion)
    {
        return new UbicacionGpsDto
        {
            Id = ubicacion.Id,
            AsignacionId = ubicacion.AsignacionId,
            IdentificadorPuntoDispositivo = ubicacion.IdentificadorPuntoDispositivo,
            Latitud = ubicacion.Latitud,
            Longitud = ubicacion.Longitud,
            PrecisionMetros = ubicacion.PrecisionMetros,
            VelocidadMetrosPorSegundo = ubicacion.VelocidadMetrosPorSegundo,
            FechaCapturaUtc = ubicacion.FechaCapturaUtc,
            FechaRecepcionUtc = ubicacion.FechaRecepcionUtc
        };
    }
}

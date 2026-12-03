using Distribucion.Application.DTOs.Asignaciones;
using Distribucion.Application.DTOs.Visitas;
using Distribucion.Application.Exceptions;
using Distribucion.Application.Interfaces;
using Distribucion.Domain.Entities;

namespace Distribucion.Application.Services;

public sealed class VisitaService : IVisitaService
{
    private readonly IVisitaRepository _visitaRepository;

    public VisitaService(IVisitaRepository visitaRepository)
    {
        _visitaRepository = visitaRepository;
    }

    public async Task<IReadOnlyList<VisitaAsignacionDto>?> ObtenerPorAsignacionAsync(
        int asignacionId,
        CancellationToken cancellationToken)
    {
        var visitas = await _visitaRepository.ObtenerPorAsignacionAsync(asignacionId, cancellationToken);
        return visitas?.OrderBy(visita => visita.ParadaRuta.Orden).Select(ConvertirADto).ToArray();
    }

    public async Task<VisitaAsignacionDto?> ObtenerPorIdAsync(
        int asignacionId,
        int visitaId,
        CancellationToken cancellationToken)
    {
        var visita = await _visitaRepository.ObtenerPorIdAsync(asignacionId, visitaId, cancellationToken);
        return visita is null ? null : ConvertirADto(visita);
    }

    public Task<bool> IniciarTrasladoAsync(int asignacionId, int visitaId, CancellationToken cancellationToken)
    {
        return EjecutarTransicionAsync(
            asignacionId,
            visitaId,
            visita => visita.IniciarTraslado(),
            cancellationToken);
    }

    public Task<bool> RegistrarLlegadaAsync(int asignacionId, int visitaId, CancellationToken cancellationToken)
    {
        return EjecutarTransicionAsync(
            asignacionId,
            visitaId,
            visita => visita.RegistrarLlegada(DateTimeOffset.UtcNow),
            cancellationToken);
    }

    public Task<bool> CompletarAsync(int asignacionId, int visitaId, CancellationToken cancellationToken)
    {
        return EjecutarTransicionAsync(
            asignacionId,
            visitaId,
            visita => visita.Completar(DateTimeOffset.UtcNow),
            cancellationToken);
    }

    public Task<bool> MarcarNoCompletadaAsync(
        int asignacionId,
        int visitaId,
        MarcarVisitaNoCompletadaDto solicitud,
        CancellationToken cancellationToken)
    {
        return EjecutarTransicionAsync(
            asignacionId,
            visitaId,
            visita => visita.MarcarNoCompletada(solicitud.Comentario, DateTimeOffset.UtcNow),
            cancellationToken);
    }

    private async Task<bool> EjecutarTransicionAsync(
        int asignacionId,
        int visitaId,
        Action<Visita> transicion,
        CancellationToken cancellationToken)
    {
        await using var transaction = await _visitaRepository.IniciarTransaccionAsync(cancellationToken);
        if (!await _visitaRepository.BloquearAsignacionAsync(asignacionId, cancellationToken))
        {
            return false;
        }

        var visita = await _visitaRepository.ObtenerParaActualizarAsync(
            asignacionId,
            visitaId,
            cancellationToken);
        if (visita is null)
        {
            return false;
        }

        try
        {
            transicion(visita);
        }
        catch (InvalidOperationException exception)
        {
            throw new ResourceConflictException(exception.Message, exception);
        }

        await _visitaRepository.GuardarCambiosAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    private static VisitaAsignacionDto ConvertirADto(Visita visita)
    {
        return new VisitaAsignacionDto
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
        };
    }
}

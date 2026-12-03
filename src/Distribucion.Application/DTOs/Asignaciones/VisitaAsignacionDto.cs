using Distribucion.Domain.Enums;

namespace Distribucion.Application.DTOs.Asignaciones;

public sealed class VisitaAsignacionDto
{
    public int Id { get; init; }
    public int ParadaRutaId { get; init; }
    public int TiendaId { get; init; }
    public int Orden { get; init; }
    public string NombreTiendaSnapshot { get; init; } = string.Empty;
    public string DireccionTiendaSnapshot { get; init; } = string.Empty;
    public decimal LatitudTiendaSnapshot { get; init; }
    public decimal LongitudTiendaSnapshot { get; init; }
    public EstadoVisita Estado { get; init; }
    public DateTimeOffset? FechaHoraLlegadaUtc { get; init; }
    public DateTimeOffset? FechaHoraFinalizacionUtc { get; init; }
    public string? Comentario { get; init; }
}

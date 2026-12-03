namespace Distribucion.Application.DTOs.Asignaciones;

public sealed class AsignacionDetalleDto
{
    public AsignacionDto Asignacion { get; init; } = new();
    public IReadOnlyList<VisitaAsignacionDto> Visitas { get; init; } = Array.Empty<VisitaAsignacionDto>();
}

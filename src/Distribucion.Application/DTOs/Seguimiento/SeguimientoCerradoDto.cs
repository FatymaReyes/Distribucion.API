using Distribucion.Domain.Enums;

namespace Distribucion.Application.DTOs.Seguimiento;

public sealed class SeguimientoCerradoDto
{
    public int AsignacionId { get; init; }
    public EstadoAsignacion Estado { get; init; }
}

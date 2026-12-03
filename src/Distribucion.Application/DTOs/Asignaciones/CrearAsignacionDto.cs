using System.ComponentModel.DataAnnotations;

namespace Distribucion.Application.DTOs.Asignaciones;

public sealed class CrearAsignacionDto
{
    [Range(1, int.MaxValue)]
    public int VersionRutaId { get; init; }

    [Range(1, int.MaxValue)]
    public int ConductorId { get; init; }

    [Range(1, int.MaxValue)]
    public int VehiculoId { get; init; }
}

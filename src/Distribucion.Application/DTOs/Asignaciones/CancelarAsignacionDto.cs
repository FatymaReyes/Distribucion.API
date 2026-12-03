using System.ComponentModel.DataAnnotations;

namespace Distribucion.Application.DTOs.Asignaciones;

public sealed class CancelarAsignacionDto
{
    [StringLength(2000)]
    public string? Comentario { get; init; }
}

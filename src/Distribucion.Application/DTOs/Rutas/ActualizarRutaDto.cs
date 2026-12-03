using System.ComponentModel.DataAnnotations;

namespace Distribucion.Application.DTOs.Rutas;

public sealed class ActualizarRutaDto
{
    [Required]
    [StringLength(150)]
    [RegularExpression(@"(?s).*\S.*")]
    public string Nombre { get; init; } = string.Empty;
}
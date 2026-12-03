using System.ComponentModel.DataAnnotations;

namespace Distribucion.Application.DTOs.Visitas;

public sealed class MarcarVisitaNoCompletadaDto
{
    [Required]
    [StringLength(2000)]
    [RegularExpression(@"(?s).*\S.*")]
    public string Comentario { get; init; } = string.Empty;
}

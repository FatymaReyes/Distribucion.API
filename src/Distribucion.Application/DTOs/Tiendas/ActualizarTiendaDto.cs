using System.ComponentModel.DataAnnotations;

namespace Distribucion.Application.DTOs.Tiendas;

public sealed class ActualizarTiendaDto
{
    [Required]
    [StringLength(150)]
    [RegularExpression(@"(?s).*\S.*")]
    public string Nombre { get; init; } = string.Empty;

    [Required]
    [StringLength(500)]
    [RegularExpression(@"(?s).*\S.*")]
    public string Direccion { get; init; } = string.Empty;

    [Required]
    [Range(typeof(decimal), "-90", "90")]
    public decimal? Latitud { get; init; }

    [Required]
    [Range(typeof(decimal), "-180", "180")]
    public decimal? Longitud { get; init; }
}
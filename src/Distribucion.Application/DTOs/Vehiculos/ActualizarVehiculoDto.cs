using System.ComponentModel.DataAnnotations;

namespace Distribucion.Application.DTOs.Vehiculos;

public sealed class ActualizarVehiculoDto : IValidatableObject
{
    [Required]
    [StringLength(100)]
    [RegularExpression(@"(?s).*\S.*")]
    public string Marca { get; init; } = string.Empty;

    [Required]
    [StringLength(100)]
    [RegularExpression(@"(?s).*\S.*")]
    public string Modelo { get; init; } = string.Empty;

    [Required]
    [StringLength(20)]
    [RegularExpression(@"(?s).*\S.*")]
    public string Placas { get; init; } = string.Empty;

    [Required]
    [Range(typeof(decimal), "0.001", "999999999.999")]
    public decimal? CapacidadCarga { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (CapacidadCarga.HasValue && decimal.Round(CapacidadCarga.Value, 3) != CapacidadCarga.Value)
        {
            yield return new ValidationResult(
                "La capacidad de carga no puede tener más de tres decimales.",
                new[] { nameof(CapacidadCarga) });
        }
    }
}
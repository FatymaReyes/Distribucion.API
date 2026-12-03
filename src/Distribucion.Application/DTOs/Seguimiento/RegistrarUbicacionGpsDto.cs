using System.ComponentModel.DataAnnotations;

namespace Distribucion.Application.DTOs.Seguimiento;

public sealed class RegistrarUbicacionGpsDto
{
    [Range(1, int.MaxValue)]
    public int AsignacionId { get; init; }

    public Guid IdentificadorPuntoDispositivo { get; init; }

    [Range(typeof(decimal), "-90", "90")]
    public decimal Latitud { get; init; }

    [Range(typeof(decimal), "-180", "180")]
    public decimal Longitud { get; init; }

    [Range(typeof(decimal), "0", "999999.99")]
    public decimal PrecisionMetros { get; init; }

    [Range(typeof(decimal), "0", "99999.999")]
    public decimal? VelocidadMetrosPorSegundo { get; init; }

    [Required]
    public DateTimeOffset? FechaCapturaUtc { get; init; }
}

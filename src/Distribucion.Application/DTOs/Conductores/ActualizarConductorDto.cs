using System.ComponentModel.DataAnnotations;

namespace Distribucion.Application.DTOs.Conductores;

public sealed class ActualizarConductorDto
{
    [Required]
    [StringLength(100)]
    public string Nombre { get; init; } = string.Empty;

    [Required]
    [StringLength(150)]
    public string Apellidos { get; init; } = string.Empty;

    [Required]
    [StringLength(30)]
    public string Telefono { get; init; } = string.Empty;

    [Required]
    [StringLength(254)]
    [EmailAddress]
    public string Correo { get; init; } = string.Empty;
}
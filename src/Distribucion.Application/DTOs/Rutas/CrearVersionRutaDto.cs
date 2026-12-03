using System.ComponentModel.DataAnnotations;

namespace Distribucion.Application.DTOs.Rutas;

public sealed class CrearVersionRutaDto
{
    [Range(1, int.MaxValue)]
    public int NumeroVersion { get; init; }
}
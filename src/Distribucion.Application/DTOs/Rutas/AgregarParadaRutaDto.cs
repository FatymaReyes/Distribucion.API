using System.ComponentModel.DataAnnotations;

namespace Distribucion.Application.DTOs.Rutas;

public sealed class AgregarParadaRutaDto
{
    [Range(1, int.MaxValue)]
    public int TiendaId { get; init; }

    [Range(1, int.MaxValue)]
    public int Orden { get; init; }
}
namespace Distribucion.Application.DTOs.Rutas;

public sealed class ParadaRutaDto
{
    public int Id { get; init; }
    public int TiendaId { get; init; }
    public int Orden { get; init; }
    public string NombreTiendaSnapshot { get; init; } = string.Empty;
    public string DireccionTiendaSnapshot { get; init; } = string.Empty;
    public decimal LatitudTiendaSnapshot { get; init; }
    public decimal LongitudTiendaSnapshot { get; init; }
}
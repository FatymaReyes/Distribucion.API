namespace Distribucion.Application.DTOs.Tiendas;

public sealed class TiendaDto
{
    public int Id { get; init; }
    public string Nombre { get; init; } = string.Empty;
    public string Direccion { get; init; } = string.Empty;
    public decimal Latitud { get; init; }
    public decimal Longitud { get; init; }
    public bool Activa { get; init; }
}
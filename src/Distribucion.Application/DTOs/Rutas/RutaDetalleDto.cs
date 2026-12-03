namespace Distribucion.Application.DTOs.Rutas;

public sealed class RutaDetalleDto
{
    public int Id { get; init; }
    public string Nombre { get; init; } = string.Empty;
    public DateTimeOffset FechaCreacion { get; init; }
    public Distribucion.Domain.Enums.EstadoRuta Estado { get; init; }
    public IReadOnlyList<VersionRutaDto> Versiones { get; init; } = Array.Empty<VersionRutaDto>();
}
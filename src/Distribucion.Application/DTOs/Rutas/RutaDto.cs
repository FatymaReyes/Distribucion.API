using Distribucion.Domain.Enums;

namespace Distribucion.Application.DTOs.Rutas;

public sealed class RutaDto
{
    public int Id { get; init; }
    public string Nombre { get; init; } = string.Empty;
    public DateTimeOffset FechaCreacion { get; init; }
    public EstadoRuta Estado { get; init; }
}
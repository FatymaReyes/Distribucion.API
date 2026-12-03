namespace Distribucion.Application.DTOs.Rutas;

public sealed class VersionRutaDto
{
    public int Id { get; init; }
    public int NumeroVersion { get; init; }
    public DateTimeOffset FechaCreacionUtc { get; init; }
    public IReadOnlyList<ParadaRutaDto> Paradas { get; init; } = Array.Empty<ParadaRutaDto>();
}
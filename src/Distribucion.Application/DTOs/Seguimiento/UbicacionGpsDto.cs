namespace Distribucion.Application.DTOs.Seguimiento;

public sealed class UbicacionGpsDto
{
    public int Id { get; init; }
    public int AsignacionId { get; init; }
    public Guid IdentificadorPuntoDispositivo { get; init; }
    public decimal Latitud { get; init; }
    public decimal Longitud { get; init; }
    public decimal PrecisionMetros { get; init; }
    public decimal? VelocidadMetrosPorSegundo { get; init; }
    public DateTimeOffset FechaCapturaUtc { get; init; }
    public DateTimeOffset FechaRecepcionUtc { get; init; }
}

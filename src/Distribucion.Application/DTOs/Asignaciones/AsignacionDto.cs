using Distribucion.Domain.Enums;

namespace Distribucion.Application.DTOs.Asignaciones;

public sealed class AsignacionDto
{
    public int Id { get; init; }
    public int ConductorId { get; init; }
    public string NombreConductor { get; init; } = string.Empty;
    public string ApellidosConductor { get; init; } = string.Empty;
    public int VehiculoId { get; init; }
    public string MarcaVehiculo { get; init; } = string.Empty;
    public string ModeloVehiculo { get; init; } = string.Empty;
    public string PlacasVehiculo { get; init; } = string.Empty;
    public int VersionRutaId { get; init; }
    public int RutaId { get; init; }
    public string NombreRuta { get; init; } = string.Empty;
    public int NumeroVersion { get; init; }
    public DateTimeOffset FechaAsignacion { get; init; }
    public EstadoAsignacion Estado { get; init; }
    public DateTimeOffset? FechaHoraInicioUtc { get; init; }
    public DateTimeOffset? FechaHoraFinUtc { get; init; }
}

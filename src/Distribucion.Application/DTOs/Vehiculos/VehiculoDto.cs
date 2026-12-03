namespace Distribucion.Application.DTOs.Vehiculos;

public sealed class VehiculoDto
{
    public int Id { get; init; }
    public string Marca { get; init; } = string.Empty;
    public string Modelo { get; init; } = string.Empty;
    public string Placas { get; init; } = string.Empty;
    public decimal CapacidadCarga { get; init; }
    public bool Activo { get; init; }
}
using Distribucion.Application.DTOs.Vehiculos;
using Distribucion.Application.Interfaces;
using Distribucion.Domain.Entities;

namespace Distribucion.Application.Services;

public sealed class VehiculoService : IVehiculoService
{
    private readonly IVehiculoRepository _vehiculoRepository;

    public VehiculoService(IVehiculoRepository vehiculoRepository)
    {
        _vehiculoRepository = vehiculoRepository;
    }

    public async Task<VehiculoDto> CrearAsync(CrearVehiculoDto solicitud, CancellationToken cancellationToken)
    {
        var vehiculo = Vehiculo.Crear(
            solicitud.Marca,
            solicitud.Modelo,
            solicitud.Placas,
            solicitud.CapacidadCarga!.Value);

        _vehiculoRepository.Agregar(vehiculo);
        await _vehiculoRepository.GuardarCambiosAsync(cancellationToken);
        return ConvertirADto(vehiculo);
    }

    public async Task<IReadOnlyList<VehiculoDto>> ObtenerTodosAsync(CancellationToken cancellationToken)
    {
        var vehiculos = await _vehiculoRepository.ObtenerTodosAsync(cancellationToken);
        return vehiculos.Select(ConvertirADto).ToArray();
    }

    public async Task<VehiculoDto?> ObtenerPorIdAsync(int id, CancellationToken cancellationToken)
    {
        var vehiculo = await _vehiculoRepository.ObtenerPorIdAsync(id, cancellationToken);
        return vehiculo is null ? null : ConvertirADto(vehiculo);
    }

    public async Task<bool> ActualizarAsync(int id, ActualizarVehiculoDto solicitud, CancellationToken cancellationToken)
    {
        var vehiculo = await _vehiculoRepository.ObtenerPorIdParaActualizarAsync(id, cancellationToken);
        if (vehiculo is null)
        {
            return false;
        }

        vehiculo.ActualizarDatos(
            solicitud.Marca,
            solicitud.Modelo,
            solicitud.Placas,
            solicitud.CapacidadCarga!.Value);
        await _vehiculoRepository.GuardarCambiosAsync(cancellationToken);
        return true;
    }

    public async Task<bool> ActivarAsync(int id, CancellationToken cancellationToken)
    {
        var vehiculo = await _vehiculoRepository.ObtenerPorIdParaActualizarAsync(id, cancellationToken);
        if (vehiculo is null)
        {
            return false;
        }

        vehiculo.Activar();
        await _vehiculoRepository.GuardarCambiosAsync(cancellationToken);
        return true;
    }

    public async Task<bool> DesactivarAsync(int id, CancellationToken cancellationToken)
    {
        var vehiculo = await _vehiculoRepository.ObtenerPorIdParaActualizarAsync(id, cancellationToken);
        if (vehiculo is null)
        {
            return false;
        }

        vehiculo.Desactivar();
        await _vehiculoRepository.GuardarCambiosAsync(cancellationToken);
        return true;
    }

    private static VehiculoDto ConvertirADto(Vehiculo vehiculo)
    {
        return new VehiculoDto
        {
            Id = vehiculo.Id,
            Marca = vehiculo.Marca,
            Modelo = vehiculo.Modelo,
            Placas = vehiculo.Placas,
            CapacidadCarga = vehiculo.CapacidadCarga,
            Activo = vehiculo.Activo
        };
    }
}
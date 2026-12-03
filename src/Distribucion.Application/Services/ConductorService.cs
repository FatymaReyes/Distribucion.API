using Distribucion.Application.DTOs.Conductores;
using Distribucion.Application.Interfaces;
using Distribucion.Domain.Entities;

namespace Distribucion.Application.Services;

public sealed class ConductorService : IConductorService
{
    private readonly IConductorRepository _conductorRepository;

    public ConductorService(IConductorRepository conductorRepository)
    {
        _conductorRepository = conductorRepository;
    }

    public async Task<ConductorDto> CrearAsync(CrearConductorDto solicitud, CancellationToken cancellationToken)
    {
        var conductor = Conductor.Crear(
            solicitud.Nombre,
            solicitud.Apellidos,
            solicitud.Telefono,
            solicitud.Correo);

        _conductorRepository.Agregar(conductor);
        await _conductorRepository.GuardarCambiosAsync(cancellationToken);

        return ConvertirADto(conductor);
    }

    public async Task<IReadOnlyList<ConductorDto>> ObtenerTodosAsync(CancellationToken cancellationToken)
    {
        var conductores = await _conductorRepository.ObtenerTodosAsync(cancellationToken);
        return conductores.Select(ConvertirADto).ToArray();
    }

    public async Task<ConductorDto?> ObtenerPorIdAsync(int id, CancellationToken cancellationToken)
    {
        var conductor = await _conductorRepository.ObtenerPorIdAsync(id, cancellationToken);
        return conductor is null ? null : ConvertirADto(conductor);
    }

    public async Task<bool> ActualizarAsync(int id, ActualizarConductorDto solicitud, CancellationToken cancellationToken)
    {
        var conductor = await _conductorRepository.ObtenerPorIdParaActualizarAsync(id, cancellationToken);
        if (conductor is null)
        {
            return false;
        }

        conductor.ActualizarDatos(
            solicitud.Nombre,
            solicitud.Apellidos,
            solicitud.Telefono,
            solicitud.Correo);
        await _conductorRepository.GuardarCambiosAsync(cancellationToken);
        return true;
    }

    public async Task<bool> ActivarAsync(int id, CancellationToken cancellationToken)
    {
        var conductor = await _conductorRepository.ObtenerPorIdParaActualizarAsync(id, cancellationToken);
        if (conductor is null)
        {
            return false;
        }

        conductor.Activar();
        await _conductorRepository.GuardarCambiosAsync(cancellationToken);
        return true;
    }

    public async Task<bool> DesactivarAsync(int id, CancellationToken cancellationToken)
    {
        return await _conductorRepository.DesactivarYRevocarSesionesAsync(id, cancellationToken);
    }

    private static ConductorDto ConvertirADto(Conductor conductor)
    {
        return new ConductorDto
        {
            Id = conductor.Id,
            Nombre = conductor.Nombre,
            Apellidos = conductor.Apellidos,
            Telefono = conductor.Telefono,
            Correo = conductor.Correo,
            Activo = conductor.Activo
        };
    }
}
using Distribucion.Application.DTOs.Tiendas;
using Distribucion.Application.Interfaces;
using Distribucion.Domain.Entities;

namespace Distribucion.Application.Services;

public sealed class TiendaService : ITiendaService
{
    private readonly ITiendaRepository _tiendaRepository;

    public TiendaService(ITiendaRepository tiendaRepository)
    {
        _tiendaRepository = tiendaRepository;
    }

    public async Task<TiendaDto> CrearAsync(CrearTiendaDto solicitud, CancellationToken cancellationToken)
    {
        var tienda = Tienda.Crear(
            solicitud.Nombre,
            solicitud.Direccion,
            solicitud.Latitud!.Value,
            solicitud.Longitud!.Value);

        _tiendaRepository.Agregar(tienda);
        await _tiendaRepository.GuardarCambiosAsync(cancellationToken);
        return ConvertirADto(tienda);
    }

    public async Task<IReadOnlyList<TiendaDto>> ObtenerTodasAsync(CancellationToken cancellationToken)
    {
        var tiendas = await _tiendaRepository.ObtenerTodasAsync(cancellationToken);
        return tiendas.Select(ConvertirADto).ToArray();
    }

    public async Task<TiendaDto?> ObtenerPorIdAsync(int id, CancellationToken cancellationToken)
    {
        var tienda = await _tiendaRepository.ObtenerPorIdAsync(id, cancellationToken);
        return tienda is null ? null : ConvertirADto(tienda);
    }

    public async Task<bool> ActualizarAsync(int id, ActualizarTiendaDto solicitud, CancellationToken cancellationToken)
    {
        var tienda = await _tiendaRepository.ObtenerPorIdParaActualizarAsync(id, cancellationToken);
        if (tienda is null)
        {
            return false;
        }

        tienda.ActualizarDatos(
            solicitud.Nombre,
            solicitud.Direccion,
            solicitud.Latitud!.Value,
            solicitud.Longitud!.Value);
        await _tiendaRepository.GuardarCambiosAsync(cancellationToken);
        return true;
    }

    public async Task<bool> ActivarAsync(int id, CancellationToken cancellationToken)
    {
        var tienda = await _tiendaRepository.ObtenerPorIdParaActualizarAsync(id, cancellationToken);
        if (tienda is null)
        {
            return false;
        }

        tienda.Activar();
        await _tiendaRepository.GuardarCambiosAsync(cancellationToken);
        return true;
    }

    public async Task<bool> DesactivarAsync(int id, CancellationToken cancellationToken)
    {
        var tienda = await _tiendaRepository.ObtenerPorIdParaActualizarAsync(id, cancellationToken);
        if (tienda is null)
        {
            return false;
        }

        tienda.Desactivar();
        await _tiendaRepository.GuardarCambiosAsync(cancellationToken);
        return true;
    }

    private static TiendaDto ConvertirADto(Tienda tienda)
    {
        return new TiendaDto
        {
            Id = tienda.Id,
            Nombre = tienda.Nombre,
            Direccion = tienda.Direccion,
            Latitud = tienda.Latitud,
            Longitud = tienda.Longitud,
            Activa = tienda.Activa
        };
    }
}
using Distribucion.API.Authorization;
using Distribucion.API.Hubs;
using Distribucion.Application.DTOs.Seguimiento;
using Distribucion.Application.Exceptions;
using Distribucion.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;

namespace Distribucion.API.Controllers;

[ApiController]
[Route("api/ubicaciones-gps")]
[Authorize(Roles = "Conductor")]
public sealed class UbicacionesGpsController : ControllerBase
{
    private readonly IUbicacionGpsService _ubicacionGpsService;
    private readonly IHubContext<SeguimientoHub> _hubContext;

    public UbicacionesGpsController(
        IUbicacionGpsService ubicacionGpsService,
        IHubContext<SeguimientoHub> hubContext)
    {
        _ubicacionGpsService = ubicacionGpsService;
        _hubContext = hubContext;
    }

    [HttpPost]
    public async Task<IActionResult> Registrar(
        [FromBody] RegistrarUbicacionGpsDto solicitud,
        CancellationToken cancellationToken)
    {
        if (!ApiAuthorization.TryGetConductorId(User, out var conductorId))
        {
            return Forbid();
        }

        try
        {
            var resultado = await _ubicacionGpsService.RegistrarAsync(conductorId, solicitud, cancellationToken);
            await _hubContext.Clients
                .Group(SeguimientoHub.NombreGrupoAsignacion(solicitud.AsignacionId))
                .SendAsync("UbicacionActualizada", resultado.Ubicacion, cancellationToken);

            return resultado.EsNuevo
                ? StatusCode(StatusCodes.Status201Created, resultado.Ubicacion)
                : Ok(resultado.Ubicacion);
        }
        catch (ResourceNotFoundException exception)
        {
            return NotFound(new ProblemDetails { Title = "Asignación no encontrada", Detail = exception.Message });
        }
        catch (ResourceConflictException exception)
        {
            return Conflict(new ProblemDetails { Title = "Conflicto de seguimiento", Detail = exception.Message });
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new ProblemDetails { Title = "Ubicación inválida", Detail = exception.Message });
        }
    }
}

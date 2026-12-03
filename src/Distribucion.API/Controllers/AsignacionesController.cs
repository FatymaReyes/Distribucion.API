using Distribucion.API.Authorization;
using Distribucion.Application.DTOs.Asignaciones;
using Distribucion.API.Hubs;
using Distribucion.Application.DTOs.Seguimiento;
using Distribucion.Application.Exceptions;
using Distribucion.Application.Interfaces;
using Distribucion.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.SignalR;

namespace Distribucion.API.Controllers
{
    [ApiController]
    [Authorize(Roles = ApiAuthorization.AssignmentReaderRoles)]
    [Route("api/asignaciones")]
    public sealed class AsignacionesController : ControllerBase
    {
        private readonly IAsignacionService _asignacionService;
        private readonly ISeguimientoGpsAccessService _seguimientoGpsAccessService;
        private readonly IHubContext<SeguimientoHub> _hubContext;

        public AsignacionesController(
            IAsignacionService asignacionService,
            ISeguimientoGpsAccessService seguimientoGpsAccessService,
            IHubContext<SeguimientoHub> hubContext)
        {
            _asignacionService = asignacionService;
            _seguimientoGpsAccessService = seguimientoGpsAccessService;
            _hubContext = hubContext;
        }

        [Authorize(Roles = ApiAuthorization.AdministradorRole)]
        [HttpPost]
        public async Task<ActionResult<AsignacionDetalleDto>> Crear(
            [FromBody] CrearAsignacionDto solicitud,
            CancellationToken cancellationToken)
        {
            try
            {
                var asignacion = await _asignacionService.CrearAsync(solicitud, cancellationToken);
                return CreatedAtAction(nameof(ObtenerPorId), new { id = asignacion.Asignacion.Id }, asignacion);
            }
            catch (ResourceNotFoundException exception)
            {
                return NotFound(new ProblemDetails { Title = "Recurso no encontrado", Detail = exception.Message });
            }
            catch (ResourceConflictException exception)
            {
                return Conflict(new ProblemDetails { Title = "Conflicto al crear la asignación", Detail = exception.Message });
            }
        }

        [HttpGet]
        public async Task<ActionResult<IReadOnlyList<AsignacionDto>>> ObtenerTodas(
            [FromQuery] int? conductorId,
            [FromQuery] EstadoAsignacion? estado,
            CancellationToken cancellationToken)
        {
            if (conductorId.HasValue && conductorId.Value <= 0)
            {
                return BadRequest(new ProblemDetails { Title = "Filtro inválido", Detail = "conductorId debe ser mayor que cero." });
            }

            if (estado.HasValue && !Enum.IsDefined(typeof(EstadoAsignacion), estado.Value))
            {
                return BadRequest(new ProblemDetails { Title = "Filtro inválido", Detail = "El estado de asignación no es válido." });
            }

            if (!User.IsInRole(ApiAuthorization.AdministradorRole))
            {
                if (!ApiAuthorization.TryGetConductorId(User, out var authenticatedConductorId))
                {
                    return Forbid();
                }

                if (conductorId.HasValue && conductorId.Value != authenticatedConductorId)
                {
                    return Forbid();
                }

                conductorId = authenticatedConductorId;
            }

            var asignaciones = await _asignacionService.ObtenerTodasAsync(conductorId, estado, cancellationToken);
            return Ok(asignaciones);
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<AsignacionDetalleDto>> ObtenerPorId(int id, CancellationToken cancellationToken)
        {
            var esAdministrador = User.IsInRole(ApiAuthorization.AdministradorRole);
            var conductorId = 0;
            if (!esAdministrador && !ApiAuthorization.TryGetConductorId(User, out conductorId))
            {
                return Forbid();
            }

            var asignacion = await _asignacionService.ObtenerPorIdAsync(id, cancellationToken);
            if (asignacion is null || (!esAdministrador && asignacion.Asignacion.ConductorId != conductorId))
            {
                return NotFound();
            }

            return Ok(asignacion);
        }

        [HttpPatch("{id:int}/iniciar")]
        public async Task<IActionResult> Iniciar(int id, CancellationToken cancellationToken)
        {
            if (!await PuedeModificarAsignacionAsync(id, cancellationToken))
            {
                return NotFound();
            }

            try
            {
                var iniciada = await _asignacionService.IniciarAsync(id, cancellationToken);
                return iniciada ? NoContent() : NotFound();
            }
            catch (ResourceConflictException exception)
            {
                return Conflict(new ProblemDetails { Title = "Conflicto al iniciar la asignación", Detail = exception.Message });
            }
        }

        [HttpPatch("{id:int}/completar")]
        public async Task<IActionResult> Completar(int id, CancellationToken cancellationToken)
        {
            if (!await PuedeModificarAsignacionAsync(id, cancellationToken))
            {
                return NotFound();
            }

            try
            {
                var completada = await _asignacionService.CompletarAsync(id, cancellationToken);
                if (!completada)
                {
                    return NotFound();
                }

                await NotificarCierreAsync(id, EstadoAsignacion.Completada, cancellationToken);
                return NoContent();
            }
            catch (ResourceConflictException exception)
            {
                return Conflict(new ProblemDetails { Title = "Conflicto al completar la asignación", Detail = exception.Message });
            }
        }

        [HttpPatch("{id:int}/cancelar")]
        public async Task<IActionResult> Cancelar(
            int id,
            [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] CancelarAsignacionDto? solicitud,
            CancellationToken cancellationToken)
        {
            if (!await PuedeModificarAsignacionAsync(id, cancellationToken))
            {
                return NotFound();
            }

            try
            {
                var cancelada = await _asignacionService.CancelarAsync(id, solicitud?.Comentario, cancellationToken);
                if (!cancelada)
                {
                    return NotFound();
                }

                await NotificarCierreAsync(id, EstadoAsignacion.Cancelada, cancellationToken);
                return NoContent();
            }
            catch (ArgumentException exception)
            {
                return BadRequest(new ProblemDetails { Title = "Datos inválidos", Detail = exception.Message });
            }
            catch (ResourceConflictException exception)
            {
                return Conflict(new ProblemDetails { Title = "Conflicto al cancelar la asignación", Detail = exception.Message });
            }
        }

        private Task<bool> PuedeModificarAsignacionAsync(int asignacionId, CancellationToken cancellationToken)
        {
            var esAdministrador = User.IsInRole(ApiAuthorization.AdministradorRole);
            int? conductorId = null;
            if (!esAdministrador)
            {
                if (!ApiAuthorization.TryGetConductorId(User, out var authenticatedConductorId))
                {
                    return Task.FromResult(false);
                }

                conductorId = authenticatedConductorId;
            }

            return _seguimientoGpsAccessService.PuedeAccederAsync(
                asignacionId,
                esAdministrador,
                conductorId,
                cancellationToken);
        }

        private Task NotificarCierreAsync(
            int asignacionId,
            EstadoAsignacion estado,
            CancellationToken cancellationToken)
        {
            var evento = new SeguimientoCerradoDto
            {
                AsignacionId = asignacionId,
                Estado = estado
            };

            return _hubContext.Clients
                .Group(SeguimientoHub.NombreGrupoAsignacion(asignacionId))
                .SendAsync("SeguimientoCerrado", evento, cancellationToken);
        }
    }
}

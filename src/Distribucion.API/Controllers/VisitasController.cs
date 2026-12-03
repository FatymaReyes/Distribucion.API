using Distribucion.API.Authorization;
using Distribucion.Application.DTOs.Asignaciones;
using Distribucion.Application.DTOs.Visitas;
using Distribucion.Application.Exceptions;
using Distribucion.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Distribucion.API.Controllers
{
    [ApiController]
    [Authorize(Roles = ApiAuthorization.AssignmentReaderRoles)]
    [Route("api/asignaciones/{asignacionId:int}/visitas")]
    public sealed class VisitasController : ControllerBase
    {
        private readonly IVisitaService _visitaService;
        private readonly ISeguimientoGpsAccessService _seguimientoGpsAccessService;

        public VisitasController(
            IVisitaService visitaService,
            ISeguimientoGpsAccessService seguimientoGpsAccessService)
        {
            _visitaService = visitaService;
            _seguimientoGpsAccessService = seguimientoGpsAccessService;
        }

        [HttpGet]
        public async Task<ActionResult<IReadOnlyList<VisitaAsignacionDto>>> ObtenerPorAsignacion(
            int asignacionId,
            CancellationToken cancellationToken)
        {
            if (!await PuedeConsultarAsignacionAsync(asignacionId, cancellationToken))
            {
                return NotFound();
            }

            var visitas = await _visitaService.ObtenerPorAsignacionAsync(asignacionId, cancellationToken);
            return visitas is null ? NotFound() : Ok(visitas);
        }

        [HttpGet("{visitaId:int}")]
        public async Task<ActionResult<VisitaAsignacionDto>> ObtenerPorId(
            int asignacionId,
            int visitaId,
            CancellationToken cancellationToken)
        {
            if (!await PuedeConsultarAsignacionAsync(asignacionId, cancellationToken))
            {
                return NotFound();
            }

            var visita = await _visitaService.ObtenerPorIdAsync(asignacionId, visitaId, cancellationToken);
            return visita is null ? NotFound() : Ok(visita);
        }

        [HttpPatch("{visitaId:int}/iniciar")]
        public Task<IActionResult> IniciarTraslado(int asignacionId, int visitaId, CancellationToken cancellationToken)
        {
            return EjecutarTransicionPropiaAsync(asignacionId, cancellationToken,
                () => _visitaService.IniciarTrasladoAsync(asignacionId, visitaId, cancellationToken));
        }

        [HttpPatch("{visitaId:int}/llegada")]
        public Task<IActionResult> RegistrarLlegada(int asignacionId, int visitaId, CancellationToken cancellationToken)
        {
            return EjecutarTransicionPropiaAsync(asignacionId, cancellationToken,
                () => _visitaService.RegistrarLlegadaAsync(asignacionId, visitaId, cancellationToken));
        }

        [HttpPatch("{visitaId:int}/completar")]
        public Task<IActionResult> Completar(int asignacionId, int visitaId, CancellationToken cancellationToken)
        {
            return EjecutarTransicionPropiaAsync(asignacionId, cancellationToken,
                () => _visitaService.CompletarAsync(asignacionId, visitaId, cancellationToken));
        }

        [HttpPatch("{visitaId:int}/no-completada")]
        public Task<IActionResult> MarcarNoCompletada(
            int asignacionId,
            int visitaId,
            [FromBody] MarcarVisitaNoCompletadaDto solicitud,
            CancellationToken cancellationToken)
        {
            return EjecutarTransicionPropiaAsync(asignacionId, cancellationToken,
                () => _visitaService.MarcarNoCompletadaAsync(asignacionId, visitaId, solicitud, cancellationToken),
                manejarArgumentoInvalido: true);
        }

        private async Task<IActionResult> EjecutarTransicionPropiaAsync(
            int asignacionId,
            CancellationToken cancellationToken,
            Func<Task<bool>> transicion,
            bool manejarArgumentoInvalido = false)
        {
            if (!await PuedeConsultarAsignacionAsync(asignacionId, cancellationToken))
            {
                return NotFound();
            }

            return await EjecutarTransicionAsync(transicion, manejarArgumentoInvalido);
        }

        private Task<bool> PuedeConsultarAsignacionAsync(int asignacionId, CancellationToken cancellationToken)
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

        private async Task<IActionResult> EjecutarTransicionAsync(
            Func<Task<bool>> transicion,
            bool manejarArgumentoInvalido = false)
        {
            try
            {
                return await transicion() ? NoContent() : NotFound();
            }
            catch (ResourceConflictException exception)
            {
                return Conflict(new ProblemDetails { Title = "Conflicto en la transición de visita", Detail = exception.Message });
            }
            catch (ArgumentException exception) when (manejarArgumentoInvalido)
            {
                return BadRequest(new ProblemDetails { Title = "Datos inválidos", Detail = exception.Message });
            }
        }
    }
}

using Distribucion.Application.DTOs.Rutas;
using Distribucion.Application.Exceptions;
using Distribucion.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Distribucion.API.Controllers
{
    [ApiController]
    [Authorize(Roles = "Administrador")]
    [Route("api/rutas/{rutaId:int}/versiones")]
    public sealed class VersionesRutaController : ControllerBase
    {
        private readonly IVersionRutaService _versionRutaService;

        public VersionesRutaController(IVersionRutaService versionRutaService)
        {
            _versionRutaService = versionRutaService;
        }

        [HttpPost]
        public async Task<ActionResult<VersionRutaDto>> Crear(
            int rutaId,
            [FromBody] CrearVersionRutaDto solicitud,
            CancellationToken cancellationToken)
        {
            try
            {
                var version = await _versionRutaService.CrearAsync(rutaId, solicitud, cancellationToken);
                return version is null
                    ? NotFound()
                    : CreatedAtAction(
                        nameof(ObtenerPorId),
                        new { rutaId, versionRutaId = version.Id },
                        version);
            }
            catch (ResourceConflictException exception)
            {
                return Conflict(new ProblemDetails { Title = "Conflicto de versión", Detail = exception.Message });
            }
        }

        [HttpGet]
        public async Task<ActionResult<IReadOnlyList<VersionRutaDto>>> ObtenerTodas(
            int rutaId,
            CancellationToken cancellationToken)
        {
            var versiones = await _versionRutaService.ObtenerTodasAsync(rutaId, cancellationToken);
            return versiones is null ? NotFound() : Ok(versiones);
        }

        [HttpGet("{versionRutaId:int}")]
        public async Task<ActionResult<VersionRutaDto>> ObtenerPorId(
            int rutaId,
            int versionRutaId,
            CancellationToken cancellationToken)
        {
            var version = await _versionRutaService.ObtenerPorIdAsync(rutaId, versionRutaId, cancellationToken);
            return version is null ? NotFound() : Ok(version);
        }

        [HttpPost("{versionRutaId:int}/paradas")]
        public async Task<ActionResult<ParadaRutaDto>> AgregarParada(
            int rutaId,
            int versionRutaId,
            [FromBody] AgregarParadaRutaDto solicitud,
            CancellationToken cancellationToken)
        {
            try
            {
                var parada = await _versionRutaService.AgregarParadaAsync(
                    rutaId,
                    versionRutaId,
                    solicitud,
                    cancellationToken);
                return parada is null
                    ? NotFound()
                    : CreatedAtAction(
                        nameof(ObtenerParadas),
                        new { rutaId, versionRutaId },
                        parada);
            }
            catch (ResourceNotFoundException exception)
            {
                return NotFound(new ProblemDetails { Title = "Recurso no encontrado", Detail = exception.Message });
            }
            catch (ResourceConflictException exception)
            {
                return Conflict(new ProblemDetails { Title = "Conflicto en la definición de ruta", Detail = exception.Message });
            }
        }

        [HttpGet("{versionRutaId:int}/paradas")]
        public async Task<ActionResult<IReadOnlyList<ParadaRutaDto>>> ObtenerParadas(
            int rutaId,
            int versionRutaId,
            CancellationToken cancellationToken)
        {
            var paradas = await _versionRutaService.ObtenerParadasAsync(rutaId, versionRutaId, cancellationToken);
            return paradas is null ? NotFound() : Ok(paradas);
        }
    }
}
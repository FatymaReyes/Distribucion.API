using Distribucion.Application.DTOs.Conductores;
using Distribucion.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Distribucion.API.Controllers
{
    [ApiController]
    [Authorize(Roles = "Administrador")]
    [Route("api/conductores")]
    public sealed class ConductoresController : ControllerBase
    {
        private readonly IConductorService _conductorService;

        public ConductoresController(IConductorService conductorService)
        {
            _conductorService = conductorService;
        }

        [HttpPost]
        public async Task<ActionResult<ConductorDto>> Crear(
            [FromBody] CrearConductorDto solicitud,
            CancellationToken cancellationToken)
        {
            var conductor = await _conductorService.CrearAsync(solicitud, cancellationToken);
            return CreatedAtAction(nameof(ObtenerPorId), new { id = conductor.Id }, conductor);
        }

        [HttpGet]
        public async Task<ActionResult<IReadOnlyList<ConductorDto>>> ObtenerTodos(CancellationToken cancellationToken)
        {
            var conductores = await _conductorService.ObtenerTodosAsync(cancellationToken);
            return Ok(conductores);
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<ConductorDto>> ObtenerPorId(int id, CancellationToken cancellationToken)
        {
            var conductor = await _conductorService.ObtenerPorIdAsync(id, cancellationToken);
            return conductor is null ? NotFound() : Ok(conductor);
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> Actualizar(
            int id,
            [FromBody] ActualizarConductorDto solicitud,
            CancellationToken cancellationToken)
        {
            var actualizado = await _conductorService.ActualizarAsync(id, solicitud, cancellationToken);
            return actualizado ? NoContent() : NotFound();
        }

        [HttpPatch("{id:int}/activar")]
        public async Task<IActionResult> Activar(int id, CancellationToken cancellationToken)
        {
            var actualizado = await _conductorService.ActivarAsync(id, cancellationToken);
            return actualizado ? NoContent() : NotFound();
        }

        [HttpPatch("{id:int}/desactivar")]
        public async Task<IActionResult> Desactivar(int id, CancellationToken cancellationToken)
        {
            var actualizado = await _conductorService.DesactivarAsync(id, cancellationToken);
            return actualizado ? NoContent() : NotFound();
        }
    }
}
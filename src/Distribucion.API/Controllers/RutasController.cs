using Distribucion.Application.DTOs.Rutas;
using Distribucion.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Distribucion.API.Controllers
{
    [ApiController]
    [Authorize(Roles = "Administrador")]
    [Route("api/rutas")]
    public sealed class RutasController : ControllerBase
    {
        private readonly IRutaService _rutaService;

        public RutasController(IRutaService rutaService)
        {
            _rutaService = rutaService;
        }

        [HttpPost]
        public async Task<ActionResult<RutaDto>> Crear(
            [FromBody] CrearRutaDto solicitud,
            CancellationToken cancellationToken)
        {
            var ruta = await _rutaService.CrearAsync(solicitud, cancellationToken);
            return CreatedAtAction(nameof(ObtenerPorId), new { id = ruta.Id }, ruta);
        }

        [HttpGet]
        public async Task<ActionResult<IReadOnlyList<RutaDto>>> ObtenerTodas(CancellationToken cancellationToken)
        {
            var rutas = await _rutaService.ObtenerTodasAsync(cancellationToken);
            return Ok(rutas);
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<RutaDetalleDto>> ObtenerPorId(int id, CancellationToken cancellationToken)
        {
            var ruta = await _rutaService.ObtenerPorIdAsync(id, cancellationToken);
            return ruta is null ? NotFound() : Ok(ruta);
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> Actualizar(
            int id,
            [FromBody] ActualizarRutaDto solicitud,
            CancellationToken cancellationToken)
        {
            var actualizado = await _rutaService.ActualizarAsync(id, solicitud, cancellationToken);
            return actualizado ? NoContent() : NotFound();
        }

        [HttpPatch("{id:int}/activar")]
        public async Task<IActionResult> Activar(int id, CancellationToken cancellationToken)
        {
            var actualizado = await _rutaService.ActivarAsync(id, cancellationToken);
            return actualizado ? NoContent() : NotFound();
        }

        [HttpPatch("{id:int}/desactivar")]
        public async Task<IActionResult> Desactivar(int id, CancellationToken cancellationToken)
        {
            var actualizado = await _rutaService.DesactivarAsync(id, cancellationToken);
            return actualizado ? NoContent() : NotFound();
        }
    }
}
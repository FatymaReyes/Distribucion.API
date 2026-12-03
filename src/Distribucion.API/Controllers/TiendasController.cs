using Distribucion.Application.DTOs.Tiendas;
using Distribucion.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Distribucion.API.Controllers
{
    [ApiController]
    [Authorize(Roles = "Administrador")]
    [Route("api/tiendas")]
    public sealed class TiendasController : ControllerBase
    {
        private readonly ITiendaService _tiendaService;

        public TiendasController(ITiendaService tiendaService)
        {
            _tiendaService = tiendaService;
        }

        [HttpPost]
        public async Task<ActionResult<TiendaDto>> Crear(
            [FromBody] CrearTiendaDto solicitud,
            CancellationToken cancellationToken)
        {
            var tienda = await _tiendaService.CrearAsync(solicitud, cancellationToken);
            return CreatedAtAction(nameof(ObtenerPorId), new { id = tienda.Id }, tienda);
        }

        [HttpGet]
        public async Task<ActionResult<IReadOnlyList<TiendaDto>>> ObtenerTodas(CancellationToken cancellationToken)
        {
            var tiendas = await _tiendaService.ObtenerTodasAsync(cancellationToken);
            return Ok(tiendas);
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<TiendaDto>> ObtenerPorId(int id, CancellationToken cancellationToken)
        {
            var tienda = await _tiendaService.ObtenerPorIdAsync(id, cancellationToken);
            return tienda is null ? NotFound() : Ok(tienda);
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> Actualizar(
            int id,
            [FromBody] ActualizarTiendaDto solicitud,
            CancellationToken cancellationToken)
        {
            var actualizado = await _tiendaService.ActualizarAsync(id, solicitud, cancellationToken);
            return actualizado ? NoContent() : NotFound();
        }

        [HttpPatch("{id:int}/activar")]
        public async Task<IActionResult> Activar(int id, CancellationToken cancellationToken)
        {
            var actualizado = await _tiendaService.ActivarAsync(id, cancellationToken);
            return actualizado ? NoContent() : NotFound();
        }

        [HttpPatch("{id:int}/desactivar")]
        public async Task<IActionResult> Desactivar(int id, CancellationToken cancellationToken)
        {
            var actualizado = await _tiendaService.DesactivarAsync(id, cancellationToken);
            return actualizado ? NoContent() : NotFound();
        }
    }
}
using Distribucion.Application.DTOs.Vehiculos;
using Distribucion.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Distribucion.API.Controllers
{
    [ApiController]
    [Authorize(Roles = "Administrador")]
    [Route("api/vehiculos")]
    public sealed class VehiculosController : ControllerBase
    {
        private readonly IVehiculoService _vehiculoService;

        public VehiculosController(IVehiculoService vehiculoService)
        {
            _vehiculoService = vehiculoService;
        }

        [HttpPost]
        public async Task<ActionResult<VehiculoDto>> Crear(
            [FromBody] CrearVehiculoDto solicitud,
            CancellationToken cancellationToken)
        {
            var vehiculo = await _vehiculoService.CrearAsync(solicitud, cancellationToken);
            return CreatedAtAction(nameof(ObtenerPorId), new { id = vehiculo.Id }, vehiculo);
        }

        [HttpGet]
        public async Task<ActionResult<IReadOnlyList<VehiculoDto>>> ObtenerTodos(CancellationToken cancellationToken)
        {
            var vehiculos = await _vehiculoService.ObtenerTodosAsync(cancellationToken);
            return Ok(vehiculos);
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<VehiculoDto>> ObtenerPorId(int id, CancellationToken cancellationToken)
        {
            var vehiculo = await _vehiculoService.ObtenerPorIdAsync(id, cancellationToken);
            return vehiculo is null ? NotFound() : Ok(vehiculo);
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> Actualizar(
            int id,
            [FromBody] ActualizarVehiculoDto solicitud,
            CancellationToken cancellationToken)
        {
            var actualizado = await _vehiculoService.ActualizarAsync(id, solicitud, cancellationToken);
            return actualizado ? NoContent() : NotFound();
        }

        [HttpPatch("{id:int}/activar")]
        public async Task<IActionResult> Activar(int id, CancellationToken cancellationToken)
        {
            var actualizado = await _vehiculoService.ActivarAsync(id, cancellationToken);
            return actualizado ? NoContent() : NotFound();
        }

        [HttpPatch("{id:int}/desactivar")]
        public async Task<IActionResult> Desactivar(int id, CancellationToken cancellationToken)
        {
            var actualizado = await _vehiculoService.DesactivarAsync(id, cancellationToken);
            return actualizado ? NoContent() : NotFound();
        }
    }
}
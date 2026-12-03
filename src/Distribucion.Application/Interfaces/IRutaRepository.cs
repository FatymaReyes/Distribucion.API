using Distribucion.Domain.Entities;

namespace Distribucion.Application.Interfaces;

public interface IRutaRepository
{
    Task<IReadOnlyList<Ruta>> ObtenerTodasAsync(CancellationToken cancellationToken);
    Task<Ruta?> ObtenerPorIdConHistorialAsync(int id, CancellationToken cancellationToken);
    Task<Ruta?> ObtenerPorIdParaActualizarAsync(int id, CancellationToken cancellationToken);
    void Agregar(Ruta ruta);
    Task GuardarCambiosAsync(CancellationToken cancellationToken);
}
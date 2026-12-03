using Distribucion.Application.DTOs.Asignaciones;
using Distribucion.Application.DTOs.Visitas;

namespace Distribucion.Application.Interfaces;

public interface IVisitaService
{
    Task<IReadOnlyList<VisitaAsignacionDto>?> ObtenerPorAsignacionAsync(int asignacionId, CancellationToken cancellationToken);
    Task<VisitaAsignacionDto?> ObtenerPorIdAsync(int asignacionId, int visitaId, CancellationToken cancellationToken);
    Task<bool> IniciarTrasladoAsync(int asignacionId, int visitaId, CancellationToken cancellationToken);
    Task<bool> RegistrarLlegadaAsync(int asignacionId, int visitaId, CancellationToken cancellationToken);
    Task<bool> CompletarAsync(int asignacionId, int visitaId, CancellationToken cancellationToken);
    Task<bool> MarcarNoCompletadaAsync(
        int asignacionId,
        int visitaId,
        MarcarVisitaNoCompletadaDto solicitud,
        CancellationToken cancellationToken);
}

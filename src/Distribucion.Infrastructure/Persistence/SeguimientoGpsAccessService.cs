using Distribucion.Application.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Distribucion.Infrastructure.Persistence;

public sealed class SeguimientoGpsAccessService : ISeguimientoGpsAccessService
{
    private readonly DistribucionDbContext _dbContext;

    public SeguimientoGpsAccessService(DistribucionDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<bool> PuedeAccederAsync(
        int asignacionId,
        bool esAdministrador,
        int? conductorId,
        CancellationToken cancellationToken)
    {
        if (asignacionId <= 0)
        {
            return Task.FromResult(false);
        }

        var query = _dbContext.Asignaciones
            .AsNoTracking()
            .Where(asignacion => asignacion.Id == asignacionId);

        if (!esAdministrador)
        {
            if (conductorId is not > 0)
            {
                return Task.FromResult(false);
            }

            query = query.Where(asignacion => asignacion.ConductorId == conductorId.Value);
        }

        return query.AnyAsync(cancellationToken);
    }
}

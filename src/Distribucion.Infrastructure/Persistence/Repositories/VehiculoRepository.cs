using Distribucion.Application.Interfaces;
using Distribucion.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Distribucion.Infrastructure.Persistence.Repositories;

public sealed class VehiculoRepository : IVehiculoRepository
{
    private readonly DistribucionDbContext _dbContext;

    public VehiculoRepository(DistribucionDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<Vehiculo>> ObtenerTodosAsync(CancellationToken cancellationToken)
    {
        return await _dbContext.Vehiculos
            .AsNoTracking()
            .OrderBy(vehiculo => vehiculo.Id)
            .ToListAsync(cancellationToken);
    }

    public Task<Vehiculo?> ObtenerPorIdAsync(int id, CancellationToken cancellationToken)
    {
        return _dbContext.Vehiculos
            .AsNoTracking()
            .SingleOrDefaultAsync(vehiculo => vehiculo.Id == id, cancellationToken);
    }

    public Task<Vehiculo?> ObtenerPorIdParaActualizarAsync(int id, CancellationToken cancellationToken)
    {
        return _dbContext.Vehiculos
            .SingleOrDefaultAsync(vehiculo => vehiculo.Id == id, cancellationToken);
    }

    public void Agregar(Vehiculo vehiculo)
    {
        _dbContext.Vehiculos.Add(vehiculo);
    }

    public async Task GuardarCambiosAsync(CancellationToken cancellationToken)
    {
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
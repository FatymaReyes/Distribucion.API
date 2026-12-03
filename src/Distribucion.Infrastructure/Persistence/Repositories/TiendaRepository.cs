using Distribucion.Application.Interfaces;
using Distribucion.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Distribucion.Infrastructure.Persistence.Repositories;

public sealed class TiendaRepository : ITiendaRepository
{
    private readonly DistribucionDbContext _dbContext;

    public TiendaRepository(DistribucionDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<Tienda>> ObtenerTodasAsync(CancellationToken cancellationToken)
    {
        return await _dbContext.Tiendas
            .AsNoTracking()
            .OrderBy(tienda => tienda.Id)
            .ToListAsync(cancellationToken);
    }

    public Task<Tienda?> ObtenerPorIdAsync(int id, CancellationToken cancellationToken)
    {
        return _dbContext.Tiendas
            .AsNoTracking()
            .SingleOrDefaultAsync(tienda => tienda.Id == id, cancellationToken);
    }

    public Task<Tienda?> ObtenerPorIdParaActualizarAsync(int id, CancellationToken cancellationToken)
    {
        return _dbContext.Tiendas
            .SingleOrDefaultAsync(tienda => tienda.Id == id, cancellationToken);
    }

    public void Agregar(Tienda tienda)
    {
        _dbContext.Tiendas.Add(tienda);
    }

    public async Task GuardarCambiosAsync(CancellationToken cancellationToken)
    {
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
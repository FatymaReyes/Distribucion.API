using Distribucion.Application.Interfaces;
using Distribucion.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Distribucion.Infrastructure.Persistence.Repositories;

public sealed class RutaRepository : IRutaRepository
{
    private readonly DistribucionDbContext _dbContext;

    public RutaRepository(DistribucionDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<Ruta>> ObtenerTodasAsync(CancellationToken cancellationToken)
    {
        return await _dbContext.Rutas
            .AsNoTracking()
            .OrderBy(ruta => ruta.Id)
            .ToListAsync(cancellationToken);
    }

    public Task<Ruta?> ObtenerPorIdConHistorialAsync(int id, CancellationToken cancellationToken)
    {
        return _dbContext.Rutas
            .AsNoTracking()
            .Include(ruta => ruta.Versiones)
                .ThenInclude(version => version.Paradas)
            .SingleOrDefaultAsync(ruta => ruta.Id == id, cancellationToken);
    }

    public Task<Ruta?> ObtenerPorIdParaActualizarAsync(int id, CancellationToken cancellationToken)
    {
        return _dbContext.Rutas
            .SingleOrDefaultAsync(ruta => ruta.Id == id, cancellationToken);
    }

    public void Agregar(Ruta ruta)
    {
        _dbContext.Rutas.Add(ruta);
    }

    public async Task GuardarCambiosAsync(CancellationToken cancellationToken)
    {
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
using Distribucion.Application.Exceptions;
using Distribucion.Application.Interfaces;
using Distribucion.Domain.Entities;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Distribucion.Infrastructure.Persistence.Repositories;

public sealed class VisitaRepository : IVisitaRepository
{
    private readonly DistribucionDbContext _dbContext;

    public VisitaRepository(DistribucionDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<Visita>?> ObtenerPorAsignacionAsync(
        int asignacionId,
        CancellationToken cancellationToken)
    {
        var existeAsignacion = await _dbContext.Asignaciones
            .AsNoTracking()
            .AnyAsync(asignacion => asignacion.Id == asignacionId, cancellationToken);
        if (!existeAsignacion)
        {
            return null;
        }

        return await _dbContext.Visitas
            .AsNoTracking()
            .Include(visita => visita.ParadaRuta)
            .Where(visita => visita.AsignacionId == asignacionId)
            .OrderBy(visita => visita.ParadaRuta.Orden)
            .ToListAsync(cancellationToken);
    }

    public Task<Visita?> ObtenerPorIdAsync(
        int asignacionId,
        int visitaId,
        CancellationToken cancellationToken)
    {
        return _dbContext.Visitas
            .AsNoTracking()
            .Include(visita => visita.ParadaRuta)
            .SingleOrDefaultAsync(
                visita => visita.AsignacionId == asignacionId && visita.Id == visitaId,
                cancellationToken);
    }

    public async Task<IAggregateWriteTransaction> IniciarTransaccionAsync(CancellationToken cancellationToken)
    {
        var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        return new EfAggregateWriteTransaction(transaction);
    }

    public async Task<bool> BloquearAsignacionAsync(int asignacionId, CancellationToken cancellationToken)
    {
        try
        {
            var asignacion = await _dbContext.Asignaciones
                .FromSqlInterpolated(
                    $"SELECT * FROM [Asignaciones] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {asignacionId}")
                .SingleOrDefaultAsync(cancellationToken);
            return asignacion is not null;
        }
        catch (SqlException exception) when (SqlServerWriteConflict.EsConflictoRecuperable(exception))
        {
            throw SqlServerWriteConflict.CrearExcepcion(exception);
        }
    }

    public Task<Visita?> ObtenerParaActualizarAsync(
        int asignacionId,
        int visitaId,
        CancellationToken cancellationToken)
    {
        return _dbContext.Visitas
            .Include(visita => visita.Asignacion)
            .Include(visita => visita.ParadaRuta)
            .SingleOrDefaultAsync(
                visita => visita.AsignacionId == asignacionId && visita.Id == visitaId,
                cancellationToken);
    }

    public async Task GuardarCambiosAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            throw new ResourceConflictException(
                "La visita fue modificada por otra solicitud. Recarga los datos e inténtalo nuevamente.",
                exception);
        }
        catch (DbUpdateException exception) when (exception.GetBaseException() is SqlException sqlException &&
                                                  SqlServerWriteConflict.EsConflictoRecuperable(sqlException))
        {
            throw SqlServerWriteConflict.CrearExcepcion(exception);
        }
    }
}

using Distribucion.Application.Exceptions;
using Distribucion.Application.Interfaces;
using Distribucion.Domain.Entities;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Distribucion.Infrastructure.Persistence.Repositories;

public sealed class UbicacionGpsRepository : IUbicacionGpsRepository
{
    private readonly DistribucionDbContext _dbContext;

    public UbicacionGpsRepository(DistribucionDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IAggregateWriteTransaction> IniciarTransaccionAsync(CancellationToken cancellationToken)
    {
        var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        return new EfAggregateWriteTransaction(transaction);
    }

    public async Task<Asignacion?> BloquearAsignacionAsync(int asignacionId, CancellationToken cancellationToken)
    {
        try
        {
            return await _dbContext.Asignaciones
                .FromSqlInterpolated(
                    $"SELECT * FROM [Asignaciones] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {asignacionId}")
                .SingleOrDefaultAsync(cancellationToken);
        }
        catch (SqlException exception) when (SqlServerWriteConflict.EsConflictoRecuperable(exception))
        {
            throw SqlServerWriteConflict.CrearExcepcion(exception);
        }
    }

    public Task<UbicacionGps?> ObtenerPorIdentificadorAsync(
        int asignacionId,
        Guid identificadorPuntoDispositivo,
        CancellationToken cancellationToken)
    {
        return _dbContext.UbicacionesGps
            .AsNoTracking()
            .SingleOrDefaultAsync(
                ubicacion => ubicacion.AsignacionId == asignacionId &&
                             ubicacion.IdentificadorPuntoDispositivo == identificadorPuntoDispositivo,
                cancellationToken);
    }

    public void Agregar(UbicacionGps ubicacion)
    {
        _dbContext.UbicacionesGps.Add(ubicacion);
    }

    public async Task GuardarCambiosAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.GetBaseException() is SqlException sqlException &&
                                                  (sqlException.Number == 2601 || sqlException.Number == 2627))
        {
            throw new ResourceConflictException(
                "El punto GPS ya fue registrado para esta asignación.",
                exception);
        }
        catch (DbUpdateException exception) when (exception.GetBaseException() is SqlException sqlException &&
                                                  SqlServerWriteConflict.EsConflictoRecuperable(sqlException))
        {
            throw SqlServerWriteConflict.CrearExcepcion(exception);
        }
    }
}

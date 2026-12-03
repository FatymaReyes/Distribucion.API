using Distribucion.Application.Exceptions;
using Distribucion.Application.Interfaces;
using Distribucion.Domain.Entities;
using Distribucion.Domain.Enums;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Distribucion.Infrastructure.Persistence.Repositories;

public sealed class AsignacionRepository : IAsignacionRepository
{
    private readonly DistribucionDbContext _dbContext;

    public AsignacionRepository(DistribucionDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IAggregateWriteTransaction> IniciarTransaccionAsync(CancellationToken cancellationToken)
    {
        var transaction = await _dbContext.Database.BeginTransactionAsync(System.Data.IsolationLevel.ReadCommitted, cancellationToken);
        return new EfAggregateWriteTransaction(transaction);
    }

    public async Task<bool> BloquearAsignacionAsync(int id, CancellationToken cancellationToken)
    {
        try
        {
            var asignacion = await _dbContext.Asignaciones
                .FromSqlInterpolated($"SELECT * FROM [Asignaciones] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {id}")
                .SingleOrDefaultAsync(cancellationToken);
            return asignacion is not null;
        }
        catch (SqlException exception) when (SqlServerWriteConflict.EsConflictoRecuperable(exception))
        {
            throw SqlServerWriteConflict.CrearExcepcion(exception);
        }
    }

    public Task<bool> BloquearVersionAsync(int id, CancellationToken cancellationToken) =>
        SqlServerReservationLocks.BloquearVersionAsync(_dbContext, id, cancellationToken);

    public Task BloquearTiendasAsync(IReadOnlyCollection<int> tiendaIds, CancellationToken cancellationToken) =>
        SqlServerReservationLocks.BloquearTiendasAsync(_dbContext, tiendaIds, cancellationToken);

    public async Task<IReadOnlyList<ParadaRuta>> ObtenerTiendasReservadasAsync(
        IReadOnlyCollection<int> tiendaIds, CancellationToken cancellationToken)
    {
        try
        {
            return await _dbContext.Visitas.AsNoTracking()
                .Where(visita => tiendaIds.Contains(visita.ParadaRuta.TiendaId) &&
                    (visita.Asignacion.Estado == EstadoAsignacion.Pendiente || visita.Asignacion.Estado == EstadoAsignacion.EnCurso) &&
                    (visita.Estado == EstadoVisita.Pendiente || visita.Estado == EstadoVisita.EnCamino || visita.Estado == EstadoVisita.EnSitio))
                .Select(visita => visita.ParadaRuta)
                .ToListAsync(cancellationToken);
        }
        catch (SqlException exception) when (SqlServerWriteConflict.EsConflictoRecuperable(exception))
        {
            throw SqlServerWriteConflict.CrearExcepcion(exception);
        }
    }

    public async Task<IReadOnlyList<Asignacion>> ObtenerTodasAsync(
        int? conductorId,
        EstadoAsignacion? estado,
        CancellationToken cancellationToken)
    {
        var query = _dbContext.Asignaciones
            .AsNoTracking()
            .Include(asignacion => asignacion.Conductor)
            .Include(asignacion => asignacion.Vehiculo)
            .Include(asignacion => asignacion.VersionRuta)
                .ThenInclude(version => version.Ruta)
            .AsQueryable();

        if (conductorId.HasValue)
        {
            query = query.Where(asignacion => asignacion.ConductorId == conductorId.Value);
        }

        if (estado.HasValue)
        {
            query = query.Where(asignacion => asignacion.Estado == estado.Value);
        }

        return await query
            .OrderByDescending(asignacion => asignacion.FechaAsignacion)
            .ThenByDescending(asignacion => asignacion.Id)
            .ToListAsync(cancellationToken);
    }

    public Task<Asignacion?> ObtenerPorIdAsync(int id, CancellationToken cancellationToken)
    {
        return _dbContext.Asignaciones
            .AsNoTracking()
            .Include(asignacion => asignacion.Conductor)
            .Include(asignacion => asignacion.Vehiculo)
            .Include(asignacion => asignacion.VersionRuta)
                .ThenInclude(version => version.Ruta)
            .Include(asignacion => asignacion.Visitas)
                .ThenInclude(visita => visita.ParadaRuta)
            .SingleOrDefaultAsync(asignacion => asignacion.Id == id, cancellationToken);
    }

    public Task<Asignacion?> ObtenerParaTransicionAsync(int id, CancellationToken cancellationToken)
    {
        return _dbContext.Asignaciones
            .Include(asignacion => asignacion.Visitas)
            .SingleOrDefaultAsync(asignacion => asignacion.Id == id, cancellationToken);
    }

    public Task<VersionRuta?> ObtenerVersionParaCrearAsync(int versionRutaId, CancellationToken cancellationToken)
    {
        return _dbContext.VersionesRuta
            .Include(version => version.Ruta)
            .Include(version => version.Paradas)
            .SingleOrDefaultAsync(version => version.Id == versionRutaId, cancellationToken);
    }

    public Task<Conductor?> ObtenerConductorParaCrearAsync(int conductorId, CancellationToken cancellationToken)
    {
        return _dbContext.Conductores
            .SingleOrDefaultAsync(conductor => conductor.Id == conductorId, cancellationToken);
    }

    public Task<Vehiculo?> ObtenerVehiculoParaCrearAsync(int vehiculoId, CancellationToken cancellationToken)
    {
        return _dbContext.Vehiculos
            .SingleOrDefaultAsync(vehiculo => vehiculo.Id == vehiculoId, cancellationToken);
    }

    public Task<bool> ConductorTieneAsignacionActivaAsync(int conductorId, CancellationToken cancellationToken)
    {
        return _dbContext.Asignaciones
            .AsNoTracking()
            .AnyAsync(
                asignacion => asignacion.ConductorId == conductorId &&
                    (asignacion.Estado == EstadoAsignacion.Pendiente || asignacion.Estado == EstadoAsignacion.EnCurso),
                cancellationToken);
    }

    public Task<bool> VehiculoTieneAsignacionActivaAsync(int vehiculoId, CancellationToken cancellationToken)
    {
        return _dbContext.Asignaciones
            .AsNoTracking()
            .AnyAsync(
                asignacion => asignacion.VehiculoId == vehiculoId &&
                    (asignacion.Estado == EstadoAsignacion.Pendiente || asignacion.Estado == EstadoAsignacion.EnCurso),
                cancellationToken);
    }

    public void Agregar(Asignacion asignacion)
    {
        _dbContext.Asignaciones.Add(asignacion);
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
                "La asignación fue modificada por otra solicitud. Recarga los datos e inténtalo nuevamente.",
                exception);
        }
        catch (DbUpdateException exception) when (exception.GetBaseException() is SqlException sqlException &&
                                                  (sqlException.Number == 2601 || sqlException.Number == 2627))
        {
            throw new ResourceConflictException(
                "El conductor o el vehículo ya tiene una asignación pendiente o en curso, o se produjo un conflicto de unicidad.",
                exception);
        }
        catch (DbUpdateException exception) when (exception.GetBaseException() is SqlException sqlException &&
                                                  SqlServerWriteConflict.EsConflictoRecuperable(sqlException))
        {
            throw SqlServerWriteConflict.CrearExcepcion(exception);
        }
    }
}

internal static class SqlServerWriteConflict
{
    public static bool EsConflictoRecuperable(SqlException exception)
    {
        return exception.Number == 1205 || exception.Number == 1222;
    }

    public static ResourceConflictException CrearExcepcion(Exception exception)
    {
        return new ResourceConflictException(
            "La operación entró en conflicto con otra actualización. Recarga los datos e inténtalo nuevamente.",
            exception);
    }
}

internal sealed class EfAggregateWriteTransaction : IAggregateWriteTransaction
{
    private readonly Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction _transaction;

    public EfAggregateWriteTransaction(Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction transaction)
    {
        _transaction = transaction;
    }

    public async Task CommitAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _transaction.CommitAsync(cancellationToken);
        }
        catch (SqlException exception) when (SqlServerWriteConflict.EsConflictoRecuperable(exception))
        {
            throw SqlServerWriteConflict.CrearExcepcion(exception);
        }
    }

    public ValueTask DisposeAsync()
    {
        return _transaction.DisposeAsync();
    }
}

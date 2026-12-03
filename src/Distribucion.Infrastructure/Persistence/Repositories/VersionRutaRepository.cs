using Distribucion.Application.Exceptions;
using Distribucion.Application.Interfaces;
using Distribucion.Domain.Entities;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Distribucion.Infrastructure.Persistence.Repositories;

public sealed class VersionRutaRepository : IVersionRutaRepository
{
    private readonly DistribucionDbContext _dbContext;

    public VersionRutaRepository(DistribucionDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IAggregateWriteTransaction> IniciarTransaccionAsync(CancellationToken cancellationToken)
    {
        var transaction = await _dbContext.Database.BeginTransactionAsync(System.Data.IsolationLevel.ReadCommitted, cancellationToken);
        return new EfAggregateWriteTransaction(transaction);
    }

    public Task<bool> BloquearVersionAsync(int id, CancellationToken cancellationToken) =>
        SqlServerReservationLocks.BloquearVersionAsync(_dbContext, id, cancellationToken);

    public Task<Ruta?> ObtenerRutaParaCrearVersionAsync(int rutaId, CancellationToken cancellationToken)
    {
        return _dbContext.Rutas
            .Include(ruta => ruta.Versiones)
            .SingleOrDefaultAsync(ruta => ruta.Id == rutaId, cancellationToken);
    }

    public Task<Ruta?> ObtenerRutaConVersionesAsync(int rutaId, CancellationToken cancellationToken)
    {
        return _dbContext.Rutas
            .AsNoTracking()
            .Include(ruta => ruta.Versiones)
                .ThenInclude(version => version.Paradas)
            .SingleOrDefaultAsync(ruta => ruta.Id == rutaId, cancellationToken);
    }

    public Task<VersionRuta?> ObtenerVersionConParadasAsync(
        int rutaId,
        int versionRutaId,
        CancellationToken cancellationToken)
    {
        return _dbContext.VersionesRuta
            .AsNoTracking()
            .Include(version => version.Paradas)
            .SingleOrDefaultAsync(
                version => version.RutaId == rutaId && version.Id == versionRutaId,
                cancellationToken);
    }

    public Task<VersionRuta?> ObtenerVersionParaAgregarParadaAsync(
        int rutaId,
        int versionRutaId,
        CancellationToken cancellationToken)
    {
        return _dbContext.VersionesRuta
            .Include(version => version.Paradas)
            .Include(version => version.Asignaciones)
            .SingleOrDefaultAsync(
                version => version.RutaId == rutaId && version.Id == versionRutaId,
                cancellationToken);
    }

    public Task<Tienda?> ObtenerTiendaParaAgregarAsync(int tiendaId, CancellationToken cancellationToken)
    {
        return _dbContext.Tiendas
            .SingleOrDefaultAsync(tienda => tienda.Id == tiendaId, cancellationToken);
    }

    public void AgregarVersion(VersionRuta version)
    {
        _dbContext.VersionesRuta.Add(version);
    }

    public void AgregarParada(ParadaRuta parada)
    {
        _dbContext.ParadasRuta.Add(parada);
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
                "El número de versión, orden o tienda ya está registrado en esta definición de ruta.",
                exception);
        }
        catch (DbUpdateException exception) when (exception.GetBaseException() is SqlException sqlException &&
                                                  SqlServerWriteConflict.EsConflictoRecuperable(sqlException))
        {
            throw SqlServerWriteConflict.CrearExcepcion(exception);
        }
    }
}
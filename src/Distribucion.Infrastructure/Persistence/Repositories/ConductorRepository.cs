using Distribucion.Application.Interfaces;
using Distribucion.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Distribucion.Infrastructure.Persistence.Repositories;

public sealed class ConductorRepository : IConductorRepository
{
    private readonly DistribucionDbContext _dbContext;
    private readonly SqlServerApplicationLock _applicationLock;
    private readonly TimeProvider _timeProvider;

    public ConductorRepository(
        DistribucionDbContext dbContext,
        SqlServerApplicationLock applicationLock,
        TimeProvider timeProvider)
    {
        _dbContext = dbContext;
        _applicationLock = applicationLock;
        _timeProvider = timeProvider;
    }

    public async Task<IReadOnlyList<Conductor>> ObtenerTodosAsync(CancellationToken cancellationToken)
    {
        return await _dbContext.Conductores
            .AsNoTracking()
            .OrderBy(conductor => conductor.Id)
            .ToListAsync(cancellationToken);
    }

    public Task<Conductor?> ObtenerPorIdAsync(int id, CancellationToken cancellationToken)
    {
        return _dbContext.Conductores
            .AsNoTracking()
            .SingleOrDefaultAsync(conductor => conductor.Id == id, cancellationToken);
    }

    public Task<Conductor?> ObtenerPorIdParaActualizarAsync(int id, CancellationToken cancellationToken)
    {
        return _dbContext.Conductores
            .SingleOrDefaultAsync(conductor => conductor.Id == id, cancellationToken);
    }

    public void Agregar(Conductor conductor)
    {
        _dbContext.Conductores.Add(conductor);
    }

    public async Task GuardarCambiosAsync(CancellationToken cancellationToken)
    {
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> DesactivarYRevocarSesionesAsync(int id, CancellationToken cancellationToken)
    {
        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        await _applicationLock.AcquireAsync(
            _dbContext,
            AuthenticationLockResources.Conductor(id),
            cancellationToken);

        var conductor = await _dbContext.Conductores
            .FromSqlInterpolated($"SELECT * FROM [Conductores] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {id}")
            .SingleOrDefaultAsync(cancellationToken);
        if (conductor is null)
        {
            return false;
        }

        var familyIds = await RefreshTokenPersistenceOperations.ObtenerFamiliasDeConductorAsync(
            _dbContext,
            id,
            cancellationToken);
        await RefreshTokenPersistenceOperations.AdquirirBloqueosDeFamiliaAsync(
            _dbContext,
            _applicationLock,
            familyIds,
            cancellationToken);

        conductor.Desactivar();
        var tokens = await _dbContext.RefreshTokens
            .FromSqlInterpolated(
                $"SELECT token.* FROM [RefreshTokens] AS token WITH (UPDLOCK, HOLDLOCK) INNER JOIN [AspNetUsers] AS account ON account.[Id] = token.[UserId] WHERE account.[ConductorId] = {id} AND token.[FechaRevocacionUtc] IS NULL ORDER BY token.[FamilyId], token.[Id]")
            .ToListAsync(cancellationToken);
        RefreshTokenPersistenceOperations.RevocarNoRevocados(tokens, _timeProvider.GetUtcNow());

        await _dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }
}
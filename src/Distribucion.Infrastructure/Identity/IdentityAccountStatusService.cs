using Distribucion.Application.Interfaces;
using Distribucion.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Distribucion.Infrastructure.Identity;

public sealed class IdentityAccountStatusService : IIdentityAccountStatusService
{
    private readonly DistribucionDbContext _dbContext;
    private readonly SqlServerApplicationLock _applicationLock;
    private readonly IAuthenticationSessionRevocationNotifier _sessionRevocationNotifier;
    private readonly TimeProvider _timeProvider;

    public IdentityAccountStatusService(
        DistribucionDbContext dbContext,
        SqlServerApplicationLock applicationLock,
        IAuthenticationSessionRevocationNotifier sessionRevocationNotifier,
        TimeProvider timeProvider)
    {
        _dbContext = dbContext;
        _applicationLock = applicationLock;
        _sessionRevocationNotifier = sessionRevocationNotifier;
        _timeProvider = timeProvider;
    }

    public async Task<bool> SetActiveAsync(
        string userId,
        bool active,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        await _applicationLock.AcquireAsync(
            _dbContext,
            AuthenticationLockResources.User(userId),
            cancellationToken);

        var user = await _dbContext.Users.SingleOrDefaultAsync(
            account => account.Id == userId,
            cancellationToken);
        if (user is null)
        {
            return false;
        }

        IReadOnlyList<Guid> revokedFamilyIds = [];
        if (active)
        {
            if (!user.Activo)
            {
                user.Activar();
                user.ConcurrencyStamp = Guid.NewGuid().ToString();
                await _dbContext.SaveChangesAsync(cancellationToken);
            }
        }
        else
        {
            var familyIds = await RefreshTokenPersistenceOperations.ObtenerFamiliasDeUsuarioAsync(
                _dbContext,
                userId,
                cancellationToken);
            revokedFamilyIds = familyIds;
            await RefreshTokenPersistenceOperations.AdquirirBloqueosDeFamiliaAsync(
                _dbContext,
                _applicationLock,
                familyIds,
                cancellationToken);

            if (user.Activo)
            {
                user.Desactivar();
                user.ConcurrencyStamp = Guid.NewGuid().ToString();
            }

            var tokens = await _dbContext.RefreshTokens
                .FromSqlInterpolated(
                    $"SELECT * FROM [RefreshTokens] WITH (UPDLOCK, HOLDLOCK) WHERE [UserId] = {userId} AND [FechaRevocacionUtc] IS NULL ORDER BY [FamilyId], [Id]")
                .ToListAsync(cancellationToken);
            RefreshTokenPersistenceOperations.RevocarNoRevocados(tokens, _timeProvider.GetUtcNow());
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        await Task.WhenAll(revokedFamilyIds.Select(
            familyId => _sessionRevocationNotifier.RevokeFamilyAsync(familyId, CancellationToken.None)));
        return true;
    }
}
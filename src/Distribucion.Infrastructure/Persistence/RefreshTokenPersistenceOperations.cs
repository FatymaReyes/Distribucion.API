using Distribucion.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Distribucion.Infrastructure.Persistence;

internal static class RefreshTokenPersistenceOperations
{
    public static Task<List<Guid>> ObtenerFamiliasDeUsuarioAsync(
        DistribucionDbContext dbContext,
        string userId,
        CancellationToken cancellationToken)
    {
        return dbContext.RefreshTokens
            .AsNoTracking()
            .Where(token => token.UserId == userId)
            .Select(token => token.FamilyId)
            .Distinct()
            .OrderBy(familyId => familyId)
            .ToListAsync(cancellationToken);
    }

    public static Task<List<Guid>> ObtenerFamiliasDeConductorAsync(
        DistribucionDbContext dbContext,
        int conductorId,
        CancellationToken cancellationToken)
    {
        return dbContext.RefreshTokens
            .AsNoTracking()
            .Where(token => dbContext.Users.Any(user =>
                user.Id == token.UserId && user.ConductorId == conductorId))
            .Select(token => token.FamilyId)
            .Distinct()
            .OrderBy(familyId => familyId)
            .ToListAsync(cancellationToken);
    }

    public static async Task AdquirirBloqueosDeFamiliaAsync(
        DistribucionDbContext dbContext,
        SqlServerApplicationLock applicationLock,
        IEnumerable<Guid> familyIds,
        CancellationToken cancellationToken)
    {
        foreach (var familyId in familyIds.Distinct().OrderBy(id => id))
        {
            await applicationLock.AcquireAsync(
                dbContext,
                AuthenticationLockResources.Family(familyId),
                cancellationToken);
        }
    }

    public static Task<List<RefreshToken>> ObtenerFamiliaParaActualizarAsync(
        DistribucionDbContext dbContext,
        Guid familyId,
        CancellationToken cancellationToken)
    {
        return dbContext.RefreshTokens
            .FromSqlInterpolated(
                $"SELECT * FROM [RefreshTokens] WITH (UPDLOCK, HOLDLOCK) WHERE [FamilyId] = {familyId} ORDER BY [FamilyId], [Id]")
            .ToListAsync(cancellationToken);
    }

    public static void RevocarNoRevocados(IEnumerable<RefreshToken> tokens, DateTimeOffset now)
    {
        foreach (var token in tokens)
        {
            if (!token.FechaRevocacionUtc.HasValue)
            {
                token.Revocar(now);
            }
        }
    }
}
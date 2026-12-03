using Distribucion.Application.DTOs.Authentication;
using Distribucion.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Distribucion.Infrastructure.Identity;

public sealed class IdentityAccountEligibilityValidator
{
    private readonly DistribucionDbContext _dbContext;
    private readonly UserManager<DistribucionUser> _userManager;

    public IdentityAccountEligibilityValidator(
        DistribucionDbContext dbContext,
        UserManager<DistribucionUser> userManager)
    {
        _dbContext = dbContext;
        _userManager = userManager;
    }

    public async Task<ValidatedIdentityAccount?> ValidateAsync(
        DistribucionUser user,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!user.Activo)
        {
            return null;
        }

        var roles = await _userManager.GetRolesAsync(user);
        if (roles.Count != 1)
        {
            return null;
        }

        var role = roles[0];
        if (role == DistribucionRoles.Conductor)
        {
            if (user.ConductorId is not int conductorId || conductorId <= 0)
            {
                return null;
            }

            var conductorActivo = await _dbContext.Conductores
                .AsNoTracking()
                .AnyAsync(
                    conductor => conductor.Id == conductorId && conductor.Activo,
                    cancellationToken);
            return conductorActivo
                ? new ValidatedIdentityAccount(user.Id, role, conductorId)
                : null;
        }

        return role == DistribucionRoles.Administrador && user.ConductorId is null
            ? new ValidatedIdentityAccount(user.Id, role, null)
            : null;
    }
}
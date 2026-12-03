using System.Globalization;
using System.Security.Claims;
using Distribucion.Application.Interfaces;
using Distribucion.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Distribucion.Infrastructure.Identity;

public sealed class JwtSessionValidator : IJwtSessionValidator
{
    private readonly DistribucionDbContext _dbContext;
    private readonly IdentityAccountEligibilityValidator _eligibilityValidator;
    private readonly UserManager<DistribucionUser> _userManager;
    private readonly TimeProvider _timeProvider;

    public JwtSessionValidator(
        DistribucionDbContext dbContext,
        IdentityAccountEligibilityValidator eligibilityValidator,
        UserManager<DistribucionUser> userManager,
        TimeProvider timeProvider)
    {
        _dbContext = dbContext;
        _eligibilityValidator = eligibilityValidator;
        _userManager = userManager;
        _timeProvider = timeProvider;
    }

    public async Task<bool> IsValidAsync(ClaimsPrincipal principal, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(principal);

        var userIds = principal.FindAll("sub").Select(claim => claim.Value).ToArray();
        var familyIds = principal.FindAll("sid").Select(claim => claim.Value).ToArray();
        var roleClaims = principal.FindAll("role").Select(claim => claim.Value).ToArray();
        var tokenIds = principal.FindAll("jti").Select(claim => claim.Value).ToArray();
        if (userIds.Length != 1 || string.IsNullOrWhiteSpace(userIds[0]) ||
            familyIds.Length != 1 || !Guid.TryParseExact(familyIds[0], "N", out var familyId) ||
            familyId == Guid.Empty || roleClaims.Length != 1 ||
            tokenIds.Length != 1 || string.IsNullOrWhiteSpace(tokenIds[0]))
        {
            return false;
        }

        cancellationToken.ThrowIfCancellationRequested();
        var user = await _userManager.FindByIdAsync(userIds[0]);
        if (user is null)
        {
            return false;
        }

        var account = await _eligibilityValidator.ValidateAsync(user, cancellationToken);
        if (account is null || !string.Equals(roleClaims[0], account.Role, StringComparison.Ordinal))
        {
            return false;
        }

        var conductorClaims = principal.FindAll("conductor_id").Select(claim => claim.Value).ToArray();
        if (account.Role == DistribucionRoles.Conductor)
        {
            if (conductorClaims.Length != 1 ||
                !int.TryParse(conductorClaims[0], NumberStyles.None, CultureInfo.InvariantCulture, out var conductorId) ||
                conductorId != account.ConductorId)
            {
                return false;
            }
        }
        else if (conductorClaims.Length != 0)
        {
            return false;
        }

        var now = _timeProvider.GetUtcNow();
        return await _dbContext.RefreshTokens
            .AsNoTracking()
            .AnyAsync(
                token => token.UserId == account.UserId &&
                         token.FamilyId == familyId &&
                         token.FechaUsoUtc == null &&
                         token.FechaRevocacionUtc == null &&
                         token.FechaExpiracionUtc > now,
                cancellationToken);
    }
}
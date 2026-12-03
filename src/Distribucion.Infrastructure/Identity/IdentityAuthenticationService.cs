using System.Security.Cryptography;
using System.Text;
using Distribucion.Application.DTOs.Authentication;
using Distribucion.Application.Interfaces;
using Distribucion.Domain.Entities;
using Distribucion.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;

namespace Distribucion.Infrastructure.Identity;

public sealed class IdentityAuthenticationService : IAuthenticationService
{
    private const int RefreshTokenEntropyBytes = 32;
    private readonly DistribucionDbContext _dbContext;
    private readonly IIdentityCredentialValidator _credentialValidator;
    private readonly IdentityAccountEligibilityValidator _eligibilityValidator;
    private readonly IJwtAccessTokenIssuer _accessTokenIssuer;
    private readonly SqlServerApplicationLock _applicationLock;
    private readonly UserManager<DistribucionUser> _userManager;
    private readonly IAuthenticationSessionRevocationNotifier _sessionRevocationNotifier;
    private readonly TimeProvider _timeProvider;

    public IdentityAuthenticationService(
        DistribucionDbContext dbContext,
        IIdentityCredentialValidator credentialValidator,
        IdentityAccountEligibilityValidator eligibilityValidator,
        IJwtAccessTokenIssuer accessTokenIssuer,
        SqlServerApplicationLock applicationLock,
        UserManager<DistribucionUser> userManager,
        IAuthenticationSessionRevocationNotifier sessionRevocationNotifier,
        TimeProvider timeProvider)
    {
        _dbContext = dbContext;
        _credentialValidator = credentialValidator;
        _eligibilityValidator = eligibilityValidator;
        _accessTokenIssuer = accessTokenIssuer;
        _applicationLock = applicationLock;
        _userManager = userManager;
        _sessionRevocationNotifier = sessionRevocationNotifier;
        _timeProvider = timeProvider;
    }

    public async Task<AuthenticationTokensResponse?> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var account = await _credentialValidator.ValidateAsync(
            request.UserName,
            request.Password,
            cancellationToken);
        if (account is null)
        {
            return null;
        }

        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        await AdquirirBloqueosDeCuentaAsync(account.UserId, account.ConductorId, cancellationToken);

        var user = await CargarUsuarioActualAsync(account.UserId, cancellationToken);
        if (user is null)
        {
            return null;
        }

        var currentAccount = await _eligibilityValidator.ValidateAsync(user, cancellationToken);
        if (!Coincide(currentAccount, account))
        {
            return null;
        }

        var now = _timeProvider.GetUtcNow();
        var refreshSecret = CrearTokenAleatorio();
        var refreshToken = RefreshToken.CrearNuevaFamilia(
            currentAccount!.UserId,
            CalcularHash(refreshSecret),
            now);
        var accessToken = _accessTokenIssuer.Issue(currentAccount, refreshToken.FamilyId, now);

        _dbContext.RefreshTokens.Add(refreshToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return CrearRespuesta(accessToken, refreshSecret, refreshToken.FechaExpiracionUtc);
    }

    public async Task<AuthenticationTokensResponse?> RefreshAsync(
        RefreshRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (!TryCalcularHash(request.RefreshToken, out var tokenHash))
        {
            return null;
        }

        var initialToken = await _dbContext.RefreshTokens
            .AsNoTracking()
            .SingleOrDefaultAsync(token => token.TokenHash == tokenHash, cancellationToken);
        if (initialToken is null)
        {
            return null;
        }

        var initialUser = await CargarUsuarioActualAsync(initialToken.UserId, cancellationToken);
        var initialConductorId = initialUser?.ConductorId;
        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        await AdquirirBloqueosDeCuentaAsync(initialToken.UserId, initialConductorId, cancellationToken);
        await _applicationLock.AcquireAsync(
            _dbContext,
            AuthenticationLockResources.Family(initialToken.FamilyId),
            cancellationToken);

        var family = await RefreshTokenPersistenceOperations.ObtenerFamiliaParaActualizarAsync(
            _dbContext,
            initialToken.FamilyId,
            cancellationToken);
        var currentToken = family.SingleOrDefault(token => token.TokenHash == tokenHash);
        if (currentToken is null)
        {
            return null;
        }

        var now = _timeProvider.GetUtcNow();
        if (currentToken.FechaUsoUtc.HasValue)
        {
            RefreshTokenPersistenceOperations.RevocarNoRevocados(family, now);
            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            await _sessionRevocationNotifier.RevokeFamilyAsync(currentToken.FamilyId, CancellationToken.None);
            return null;
        }

        if (currentToken.FechaRevocacionUtc.HasValue || currentToken.FechaExpiracionUtc <= now)
        {
            return null;
        }

        var user = await CargarUsuarioActualAsync(currentToken.UserId, cancellationToken);
        if (user is null || user.ConductorId != initialConductorId)
        {
            RefreshTokenPersistenceOperations.RevocarNoRevocados(family, now);
            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            await _sessionRevocationNotifier.RevokeFamilyAsync(currentToken.FamilyId, CancellationToken.None);
            return null;
        }

        var account = await _eligibilityValidator.ValidateAsync(user, cancellationToken);
        if (account is null)
        {
            RefreshTokenPersistenceOperations.RevocarNoRevocados(family, now);
            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            await _sessionRevocationNotifier.RevokeFamilyAsync(currentToken.FamilyId, CancellationToken.None);
            return null;
        }

        var replacementSecret = CrearTokenAleatorio();
        var replacement = currentToken.CrearReemplazo(CalcularHash(replacementSecret), now);
        currentToken.ConsumirConReemplazo(replacement, now);
        var accessToken = _accessTokenIssuer.Issue(account, currentToken.FamilyId, now);

        _dbContext.RefreshTokens.Add(replacement);
        await _dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return CrearRespuesta(accessToken, replacementSecret, replacement.FechaExpiracionUtc);
    }

    public async Task LogoutAsync(LogoutRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (!TryCalcularHash(request.RefreshToken, out var tokenHash))
        {
            return;
        }

        var token = await _dbContext.RefreshTokens
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.TokenHash == tokenHash, cancellationToken);
        if (token is null)
        {
            return;
        }

        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        await _applicationLock.AcquireAsync(
            _dbContext,
            AuthenticationLockResources.Family(token.FamilyId),
            cancellationToken);

        var family = await RefreshTokenPersistenceOperations.ObtenerFamiliaParaActualizarAsync(
            _dbContext,
            token.FamilyId,
            cancellationToken);
        if (family.Any(item => item.TokenHash == tokenHash))
        {
            RefreshTokenPersistenceOperations.RevocarNoRevocados(family, _timeProvider.GetUtcNow());
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        await _sessionRevocationNotifier.RevokeFamilyAsync(token.FamilyId, CancellationToken.None);
    }

    private async Task AdquirirBloqueosDeCuentaAsync(
        string userId,
        int? conductorId,
        CancellationToken cancellationToken)
    {
        await _applicationLock.AcquireAsync(
            _dbContext,
            AuthenticationLockResources.User(userId),
            cancellationToken);
        if (conductorId.HasValue)
        {
            await _applicationLock.AcquireAsync(
                _dbContext,
                AuthenticationLockResources.Conductor(conductorId.Value),
                cancellationToken);
        }
    }

    private async Task<DistribucionUser?> CargarUsuarioActualAsync(
        string userId,
        CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user is not null)
        {
            var entry = _dbContext.Entry(user);
            await entry.ReloadAsync(cancellationToken);
            if (entry.State == EntityState.Detached)
            {
                return null;
            }
        }

        return user;
    }

    private static bool Coincide(ValidatedIdentityAccount? current, ValidatedIdentityAccount expected)
    {
        return current is not null &&
               string.Equals(current.UserId, expected.UserId, StringComparison.Ordinal) &&
               string.Equals(current.Role, expected.Role, StringComparison.Ordinal) &&
               current.ConductorId == expected.ConductorId;
    }

    private static AuthenticationTokensResponse CrearRespuesta(
        IssuedAccessToken accessToken,
        string refreshSecret,
        DateTimeOffset refreshExpiresAtUtc)
    {
        return new AuthenticationTokensResponse(
            accessToken.Token,
            accessToken.ExpiresAtUtc,
            refreshSecret,
            refreshExpiresAtUtc);
    }

    private static string CrearTokenAleatorio()
    {
        var randomBytes = RandomNumberGenerator.GetBytes(RefreshTokenEntropyBytes);
        try
        {
            return WebEncoders.Base64UrlEncode(randomBytes);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(randomBytes);
        }
    }

    private static string CalcularHash(string token)
    {
        var tokenBytes = Encoding.UTF8.GetBytes(token);
        try
        {
            return Convert.ToHexString(SHA256.HashData(tokenBytes)).ToLowerInvariant();
        }
        finally
        {
            CryptographicOperations.ZeroMemory(tokenBytes);
        }
    }

    private static bool TryCalcularHash(string? token, out string tokenHash)
    {
        tokenHash = string.Empty;
        if (token is null || token.Length != 43 ||
            token.Any(character => !(char.IsAsciiLetterOrDigit(character) || character is '-' or '_')))
        {
            return false;
        }

        byte[] decoded;
        try
        {
            decoded = WebEncoders.Base64UrlDecode(token);
        }
        catch (FormatException)
        {
            return false;
        }

        try
        {
            if (decoded.Length != RefreshTokenEntropyBytes)
            {
                return false;
            }

            tokenHash = CalcularHash(token);
            return true;
        }
        finally
        {
            CryptographicOperations.ZeroMemory(decoded);
        }
    }
}
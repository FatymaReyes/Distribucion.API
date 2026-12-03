using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using Distribucion.Application.DTOs.Authentication;
using Distribucion.Application.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace Distribucion.Infrastructure.Identity;

public sealed class JwtAccessTokenIssuer : IJwtAccessTokenIssuer, IDisposable
{
    private const int AccessTokenLifetimeMinutes = 15;
    private const int MinimumRsaKeySizeBits = 2048;
    private readonly object _signingLock = new();
    private readonly RSA _rsa;
    private readonly SigningCredentials _credentials;
    private readonly string _issuer;
    private readonly string _audience;
    private readonly string _keyId;

    public JwtAccessTokenIssuer(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        _issuer = configuration["Jwt:Issuer"] ?? string.Empty;
        _audience = configuration["Jwt:Audience"] ?? string.Empty;
        _keyId = configuration["Jwt:SigningKey:KeyId"] ?? string.Empty;
        var privateKeyPem = configuration["Jwt:SigningKey:PrivateKeyPem"];

        if (string.IsNullOrWhiteSpace(_issuer) || string.IsNullOrWhiteSpace(_audience))
        {
            throw new InvalidOperationException("La emisión JWT requiere Jwt:Issuer y Jwt:Audience.");
        }

        if (!int.TryParse(configuration["Jwt:AccessTokenMinutes"], out var lifetimeMinutes) ||
            lifetimeMinutes != AccessTokenLifetimeMinutes)
        {
            throw new InvalidOperationException("Jwt:AccessTokenMinutes debe ser 15.");
        }

        if (string.IsNullOrWhiteSpace(_keyId) || string.IsNullOrWhiteSpace(privateKeyPem))
        {
            throw new InvalidOperationException(
                "La emisión JWT requiere Jwt:SigningKey:KeyId y Jwt:SigningKey:PrivateKeyPem.");
        }

        var validationKeyId = configuration["Jwt:ValidationKey:KeyId"];
        if (!string.IsNullOrWhiteSpace(validationKeyId) &&
            !string.Equals(_keyId, validationKeyId, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                "El kid de la clave de firma debe coincidir con la clave pública de validación activa.");
        }

        var validationPublicKeyPem = configuration["Jwt:ValidationKey:PublicKeyPem"];

        _rsa = RSA.Create();
        try
        {
            _rsa.ImportFromPem(privateKeyPem);
            if (_rsa.KeySize < MinimumRsaKeySizeBits)
            {
                _rsa.Dispose();
                throw new InvalidOperationException("La clave RSA de firma debe tener al menos 2048 bits.");
            }

            var challenge = RandomNumberGenerator.GetBytes(32);
            byte[]? signature = null;
            try
            {
                signature = _rsa.SignData(challenge, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(challenge);
                if (signature is not null)
                {
                    CryptographicOperations.ZeroMemory(signature);
                }
            }

            if (!string.IsNullOrWhiteSpace(validationPublicKeyPem))
            {
                using var validationRsa = RSA.Create();
                validationRsa.ImportFromPem(validationPublicKeyPem);
                if (validationRsa.KeySize < MinimumRsaKeySizeBits ||
                    !CoincideClavePublica(_rsa.ExportParameters(false), validationRsa.ExportParameters(false)))
                {
                    _rsa.Dispose();
                    throw new InvalidOperationException(
                        "La clave privada de firma no corresponde a Jwt:ValidationKey:PublicKeyPem.");
                }
            }
        }
        catch (Exception exception) when (exception is ArgumentException or CryptographicException)
        {
            _rsa.Dispose();
            throw new InvalidOperationException(
                "Jwt:SigningKey:PrivateKeyPem debe contener una clave privada RSA válida.");
        }

        _credentials = new SigningCredentials(
            new RsaSecurityKey(_rsa) { KeyId = _keyId },
            SecurityAlgorithms.RsaSha256);
    }

    public IssuedAccessToken Issue(
        ValidatedIdentityAccount account,
        Guid familyId,
        DateTimeOffset issuedAtUtc)
    {
        ArgumentNullException.ThrowIfNull(account);
        if (familyId == Guid.Empty)
        {
            throw new ArgumentException("La familia JWT no es válida.", nameof(familyId));
        }

        if ((account.Role == DistribucionRoles.Conductor && account.ConductorId is not > 0) ||
            (account.Role == DistribucionRoles.Administrador && account.ConductorId is not null) ||
            (account.Role != DistribucionRoles.Conductor && account.Role != DistribucionRoles.Administrador) ||
            string.IsNullOrWhiteSpace(account.UserId))
        {
            throw new InvalidOperationException("La identidad validada no es elegible para emitir un JWT.");
        }

        var issuedAt = DateTimeOffset.FromUnixTimeSeconds(issuedAtUtc.ToUnixTimeSeconds());
        var expiresAt = issuedAt.AddMinutes(AccessTokenLifetimeMinutes);
        var claims = new List<Claim>
        {
            new("sub", account.UserId),
            new("jti", Guid.NewGuid().ToString("N")),
            new("role", account.Role),
            new("sid", familyId.ToString("N")),
            new("iat", issuedAt.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture), ClaimValueTypes.Integer64)
        };

        if (account.Role == DistribucionRoles.Conductor)
        {
            claims.Add(new Claim(
                "conductor_id",
                account.ConductorId!.Value.ToString(CultureInfo.InvariantCulture)));
        }

        var jwt = new JwtSecurityToken(
            issuer: _issuer,
            audience: _audience,
            claims: claims,
            notBefore: issuedAt.UtcDateTime,
            expires: expiresAt.UtcDateTime,
            signingCredentials: _credentials);
        jwt.Header["kid"] = _keyId;

        string encodedToken;
        lock (_signingLock)
        {
            encodedToken = new JwtSecurityTokenHandler().WriteToken(jwt);
        }

        return new IssuedAccessToken(encodedToken, expiresAt);
    }

    public void Dispose() => _rsa.Dispose();

    private static bool CoincideClavePublica(RSAParameters signingKey, RSAParameters validationKey)
    {
        return signingKey.Modulus is not null &&
               signingKey.Exponent is not null &&
               validationKey.Modulus is not null &&
               validationKey.Exponent is not null &&
               CryptographicOperations.FixedTimeEquals(signingKey.Modulus, validationKey.Modulus) &&
               CryptographicOperations.FixedTimeEquals(signingKey.Exponent, validationKey.Exponent);
    }
}
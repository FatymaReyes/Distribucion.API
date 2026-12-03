using System.IdentityModel.Tokens.Jwt;
using System.Security.Cryptography;
using Distribucion.Application.Interfaces;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Microsoft.Extensions.Primitives;

namespace Distribucion.API.Authentication;

internal static class JwtBearerAuthenticationExtensions
{
    private const string SectionName = "Jwt";
    private const int AccessTokenLifetimeMinutes = JwtAccessTokenLifetimeValidator.MaximumLifetimeMinutes;
    private const int MinimumRsaKeySizeBits = 2048;
    private static readonly TimeSpan ClockSkew = TimeSpan.FromSeconds(30);

    public static IServiceCollection AddJwtBearerAuthentication(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        var settings = configuration.GetSection(SectionName).Get<JwtAuthenticationSettings>()
            ?? throw new InvalidOperationException("Falta la sección de configuración JWT.");

        ValidarConfiguracion(settings);
        var keysById = CrearClavesDeValidacion(settings, environment.IsDevelopment());

        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.MapInboundClaims = false;
                options.Events = new JwtBearerEvents
                {
                    OnMessageReceived = context =>
                    {
                        var accessToken = context.Request.Query["access_token"];
                        if (!StringValues.IsNullOrEmpty(accessToken) &&
                            context.HttpContext.Request.Path.StartsWithSegments("/hubs/seguimiento"))
                        {
                            context.Token = accessToken;
                        }

                        return Task.CompletedTask;
                    },
                    OnTokenValidated = async context =>
                    {
                        if (context.Principal is null)
                        {
                            context.Fail("La sesión no es válida.");
                            return;
                        }

                        var sessionValidator = context.HttpContext.RequestServices
                            .GetRequiredService<IJwtSessionValidator>();
                        if (!await sessionValidator.IsValidAsync(
                                context.Principal,
                                context.HttpContext.RequestAborted))
                        {
                            context.Fail("La sesión no es válida.");
                        }
                    }
                };
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    RequireSignedTokens = true,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKeyResolver = (_, _, keyId, _) =>
                    {
                        if (string.IsNullOrWhiteSpace(keyId) || !keysById.TryGetValue(keyId, out var key))
                        {
                            throw new SecurityTokenSignatureKeyNotFoundException(
                                "El token no contiene un identificador de clave reconocido.");
                        }

                        return [key];
                    },
                    TryAllIssuerSigningKeys = false,
                    ValidAlgorithms = [SecurityAlgorithms.RsaSha256],
                    ValidateIssuer = true,
                    ValidIssuer = settings.Issuer,
                    ValidateAudience = true,
                    ValidAudience = settings.Audience,
                    IgnoreTrailingSlashWhenValidatingAudience = false,
                    ValidateLifetime = true,
                    RequireExpirationTime = true,
                    ClockSkew = ClockSkew,
                    LifetimeValidator = JwtAccessTokenLifetimeValidator.Validate,
                    NameClaimType = "sub",
                    RoleClaimType = "role"
                };
            });

        services.AddAuthorization(options =>
        {
            options.FallbackPolicy = new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .Build();
        });

        return services;
    }

    private static void ValidarConfiguracion(JwtAuthenticationSettings settings)
    {
        if (string.IsNullOrWhiteSpace(settings.Issuer))
        {
            throw new InvalidOperationException("Falta la configuración Jwt:Issuer.");
        }

        if (string.IsNullOrWhiteSpace(settings.Audience))
        {
            throw new InvalidOperationException("Falta la configuración Jwt:Audience.");
        }

        if (settings.AccessTokenMinutes != AccessTokenLifetimeMinutes)
        {
            throw new InvalidOperationException("Jwt:AccessTokenMinutes debe ser 15.");
        }
    }

    private static Dictionary<string, SecurityKey> CrearClavesDeValidacion(
        JwtAuthenticationSettings settings,
        bool isDevelopment)
    {
        var keysById = new Dictionary<string, SecurityKey>(StringComparer.Ordinal);
        if (settings.ValidationKey is not null)
        {
            if (string.IsNullOrWhiteSpace(settings.ValidationKey.KeyId))
            {
                throw new InvalidOperationException("Falta la configuración Jwt:ValidationKey:KeyId.");
            }

            if (string.IsNullOrWhiteSpace(settings.ValidationKey.PublicKeyPem))
            {
                throw new InvalidOperationException("Falta la configuración Jwt:ValidationKey:PublicKeyPem.");
            }

            AgregarClaveUnica(
                keysById,
                settings.ValidationKey.KeyId,
                CrearClavePublica(settings.ValidationKey.PublicKeyPem, settings.ValidationKey.KeyId));
        }
        else
        {
            var signingKey = settings.SigningKey;
            if (!isDevelopment || signingKey is null || string.IsNullOrWhiteSpace(signingKey.PrivateKeyPem))
            {
                throw new InvalidOperationException(
                    "Falta Jwt:ValidationKey:PublicKeyPem. La validación JWT requiere una clave pública; " +
                    "la clave privada heredada solo se admite como compatibilidad en Development.");
            }

            if (string.IsNullOrWhiteSpace(signingKey.KeyId))
            {
                throw new InvalidOperationException(
                    "Falta Jwt:SigningKey:KeyId para la compatibilidad con la configuración de desarrollo existente.");
            }

            AgregarClaveUnica(
                keysById,
                signingKey.KeyId,
                CrearClavePublicaDesdeClavePrivada(signingKey.PrivateKeyPem, signingKey.KeyId));
        }

        foreach (var previousKey in settings.PreviousValidationKeys ?? [])
        {
            if (previousKey is null)
            {
                throw new InvalidOperationException(
                    "Cada elemento de Jwt:PreviousValidationKeys debe contener un kid y una clave pública.");
            }

            if (string.IsNullOrWhiteSpace(previousKey.KeyId))
            {
                throw new InvalidOperationException(
                    "Cada clave pública anterior debe tener un Jwt:PreviousValidationKeys:KeyId.");
            }

            if (string.IsNullOrWhiteSpace(previousKey.PublicKeyPem))
            {
                throw new InvalidOperationException(
                    "Cada clave pública anterior debe tener un Jwt:PreviousValidationKeys:PublicKeyPem.");
            }

            AgregarClaveUnica(
                keysById,
                previousKey.KeyId,
                CrearClavePublica(previousKey.PublicKeyPem, previousKey.KeyId));
        }

        return keysById;
    }

    private static RsaSecurityKey CrearClavePublica(string publicKeyPem, string keyId)
    {
        if (publicKeyPem.Contains("PRIVATE KEY", StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                "Jwt:ValidationKey y Jwt:PreviousValidationKeys solo admiten claves públicas RSA.");
        }

        using var rsa = RSA.Create();
        try
        {
            rsa.ImportFromPem(publicKeyPem);
        }
        catch (Exception exception) when (exception is ArgumentException or CryptographicException)
        {
            throw new InvalidOperationException(
                "La clave de validación debe contener una clave pública RSA PEM válida.");
        }

        if (rsa.KeySize < MinimumRsaKeySizeBits)
        {
            throw new InvalidOperationException("Cada clave pública RSA JWT debe tener al menos 2048 bits.");
        }

        return new RsaSecurityKey(rsa.ExportParameters(false))
        {
            KeyId = keyId
        };
    }

    private static RsaSecurityKey CrearClavePublicaDesdeClavePrivada(string privateKeyPem, string keyId)
    {
        using var rsa = RSA.Create();
        try
        {
            rsa.ImportFromPem(privateKeyPem);
            var challenge = RandomNumberGenerator.GetBytes(32);
            byte[]? signature = null;
            try
            {
                signature = rsa.SignData(challenge, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(challenge);
                if (signature is not null)
                {
                    CryptographicOperations.ZeroMemory(signature);
                }
            }
        }
        catch (Exception exception) when (exception is ArgumentException or CryptographicException)
        {
            throw new InvalidOperationException(
                "Jwt:SigningKey:PrivateKeyPem debe contener una clave privada RSA PEM válida para la compatibilidad de desarrollo.");
        }

        if (rsa.KeySize < MinimumRsaKeySizeBits)
        {
            throw new InvalidOperationException("La clave RSA de JWT debe tener al menos 2048 bits.");
        }

        return new RsaSecurityKey(rsa.ExportParameters(false))
        {
            KeyId = keyId
        };
    }

    private static void AgregarClaveUnica(
        IDictionary<string, SecurityKey> keysById,
        string keyId,
        SecurityKey key)
    {
        if (!keysById.TryAdd(keyId, key))
        {
            throw new InvalidOperationException("La configuración JWT contiene un kid duplicado.");
        }
    }

}
public sealed class JwtAuthenticationSettings
{
    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public int AccessTokenMinutes { get; set; }
    public JwtPublicValidationKeySettings? ValidationKey { get; set; }
    public JwtSigningKeySettings? SigningKey { get; set; }
    public List<JwtPublicValidationKeySettings> PreviousValidationKeys { get; set; } = [];
}

public sealed class JwtSigningKeySettings
{
    public string KeyId { get; set; } = string.Empty;
    public string PrivateKeyPem { get; set; } = string.Empty;
}

public sealed class JwtPublicValidationKeySettings
{
    public string KeyId { get; set; } = string.Empty;
    public string PublicKeyPem { get; set; } = string.Empty;
}

internal static class JwtAccessTokenLifetimeValidator
{
    internal const int MaximumLifetimeMinutes = 15;
    private static readonly TimeSpan MaximumLifetime = TimeSpan.FromMinutes(MaximumLifetimeMinutes);

    public static bool Validate(
        DateTime? notBefore,
        DateTime? expires,
        SecurityToken? securityToken,
        TokenValidationParameters? validationParameters)
    {
        if (securityToken is null || expires is null || validationParameters is null)
        {
            return false;
        }

        if (!TryGetIssuedAtSeconds(securityToken, out var issuedAtSeconds))
        {
            return false;
        }

        DateTime issuedAtUtc;
        try
        {
            issuedAtUtc = DateTimeOffset.FromUnixTimeSeconds(issuedAtSeconds).UtcDateTime;
        }
        catch (ArgumentOutOfRangeException)
        {
            return false;
        }

        var expiresUtc = expires.Value.ToUniversalTime();
        var nowUtc = DateTime.UtcNow;
        var allowedClockSkew = validationParameters.ClockSkew;

        if (expiresUtc <= issuedAtUtc || expiresUtc - issuedAtUtc > MaximumLifetime)
        {
            return false;
        }

        if (issuedAtUtc > nowUtc + allowedClockSkew || expiresUtc < nowUtc - allowedClockSkew)
        {
            return false;
        }

        if (notBefore.HasValue)
        {
            var notBeforeUtc = notBefore.Value.ToUniversalTime();
            if (notBeforeUtc > expiresUtc || notBeforeUtc > nowUtc + allowedClockSkew)
            {
                return false;
            }
        }

        return true;
    }

    private static bool TryGetIssuedAtSeconds(SecurityToken securityToken, out long issuedAtSeconds)
    {
        DateTime issuedAt;
        try
        {
            issuedAt = securityToken switch
            {
                JwtSecurityToken jwtSecurityToken => jwtSecurityToken.Payload.IssuedAt,
                JsonWebToken jsonWebToken => jsonWebToken.IssuedAt,
                _ => DateTime.MinValue
            };
        }
        catch (Exception exception) when (exception is ArgumentException or FormatException or SecurityTokenException)
        {
            issuedAtSeconds = default;
            return false;
        }

        if (issuedAt == DateTime.MinValue)
        {
            issuedAtSeconds = default;
            return false;
        }

        issuedAtSeconds = new DateTimeOffset(issuedAt.ToUniversalTime()).ToUnixTimeSeconds();
        return true;
    }
}

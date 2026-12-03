namespace Distribucion.Domain.Entities;

public sealed class RefreshToken
{
    private const int DuracionFamiliaDias = 30;

    public Guid Id { get; private set; }
    public string UserId { get; private set; } = string.Empty;
    public string TokenHash { get; private set; } = string.Empty;
    public Guid FamilyId { get; private set; }
    public DateTimeOffset FechaCreacionUtc { get; private set; }
    public DateTimeOffset FechaExpiracionUtc { get; private set; }
    public DateTimeOffset? FechaUsoUtc { get; private set; }
    public DateTimeOffset? FechaRevocacionUtc { get; private set; }
    public Guid? ReplacedByTokenId { get; private set; }
    public RefreshToken? ReplacedByToken { get; private set; }

    private RefreshToken()
    {
    }

    private RefreshToken(
        string userId,
        string tokenHash,
        Guid familyId,
        DateTimeOffset fechaCreacionUtc,
        DateTimeOffset fechaExpiracionUtc)
    {
        Id = Guid.NewGuid();
        UserId = userId;
        TokenHash = NormalizarHash(tokenHash);
        FamilyId = familyId;
        FechaCreacionUtc = fechaCreacionUtc.ToUniversalTime();
        FechaExpiracionUtc = fechaExpiracionUtc.ToUniversalTime();
    }

    public static RefreshToken CrearNuevaFamilia(
        string userId,
        string tokenHash,
        DateTimeOffset fechaCreacionUtc)
    {
        ValidarUserId(userId);
        var creacionUtc = fechaCreacionUtc.ToUniversalTime();
        return new RefreshToken(
            userId,
            tokenHash,
            Guid.NewGuid(),
            creacionUtc,
            creacionUtc.AddDays(DuracionFamiliaDias));
    }

    public RefreshToken CrearReemplazo(string tokenHash, DateTimeOffset fechaCreacionUtc)
    {
        var creacionUtc = fechaCreacionUtc.ToUniversalTime();
        ExigirActivo(creacionUtc);

        if (creacionUtc < FechaCreacionUtc)
        {
            throw new ArgumentOutOfRangeException(nameof(fechaCreacionUtc), "La creación del reemplazo no puede preceder al token original.");
        }

        return new RefreshToken(UserId, tokenHash, FamilyId, creacionUtc, FechaExpiracionUtc);
    }

    public void ConsumirConReemplazo(RefreshToken reemplazo, DateTimeOffset fechaUsoUtc)
    {
        ArgumentNullException.ThrowIfNull(reemplazo);
        var usoUtc = fechaUsoUtc.ToUniversalTime();
        ExigirActivo(usoUtc);

        if (reemplazo.Id == Id ||
            reemplazo.UserId != UserId ||
            reemplazo.FamilyId != FamilyId ||
            reemplazo.FechaExpiracionUtc != FechaExpiracionUtc ||
            reemplazo.FechaCreacionUtc != usoUtc ||
            reemplazo.FechaUsoUtc.HasValue ||
            reemplazo.FechaRevocacionUtc.HasValue)
        {
            throw new InvalidOperationException("El reemplazo debe pertenecer a la misma sesión y conservar su vencimiento absoluto.");
        }

        FechaUsoUtc = usoUtc;
        ReplacedByTokenId = reemplazo.Id;
        ReplacedByToken = reemplazo;
    }

    public void Revocar(DateTimeOffset fechaRevocacionUtc)
    {
        if (FechaRevocacionUtc.HasValue)
        {
            throw new InvalidOperationException("El token ya fue revocado.");
        }

        var revocacionUtc = fechaRevocacionUtc.ToUniversalTime();
        if (revocacionUtc < FechaCreacionUtc)
        {
            throw new ArgumentOutOfRangeException(nameof(fechaRevocacionUtc), "La revocación no puede preceder a la creación del token.");
        }

        if (FechaUsoUtc.HasValue && revocacionUtc < FechaUsoUtc.Value)
        {
            throw new ArgumentOutOfRangeException(nameof(fechaRevocacionUtc), "La revocación no puede preceder al consumo del token.");
        }

        FechaRevocacionUtc = revocacionUtc;
    }

    private void ExigirActivo(DateTimeOffset fechaUtc)
    {
        if (FechaUsoUtc.HasValue || FechaRevocacionUtc.HasValue)
        {
            throw new InvalidOperationException("El token ya fue consumido o revocado.");
        }

        if (fechaUtc >= FechaExpiracionUtc)
        {
            throw new InvalidOperationException("El token ha expirado.");
        }
    }

    private static void ValidarUserId(string userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new ArgumentException("El identificador de usuario es obligatorio.", nameof(userId));
        }
    }

    private static string NormalizarHash(string tokenHash)
    {
        if (tokenHash is null || tokenHash.Length != 64 || tokenHash.Any(caracter => !Uri.IsHexDigit(caracter)))
        {
            throw new ArgumentException("TokenHash debe ser una cadena hexadecimal SHA-256 de 64 caracteres.", nameof(tokenHash));
        }

        return tokenHash.ToLowerInvariant();
    }
}

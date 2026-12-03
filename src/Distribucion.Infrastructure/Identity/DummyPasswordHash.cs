namespace Distribucion.Infrastructure.Identity;

public sealed class DummyPasswordHash
{
    internal string Value { get; }

    public DummyPasswordHash(string value)
    {
        Value = string.IsNullOrWhiteSpace(value)
            ? throw new ArgumentException("Se requiere un hash ficticio válido.", nameof(value))
            : value;
    }
}
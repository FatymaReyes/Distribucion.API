using Distribucion.Domain.Enums;

namespace Distribucion.Domain.Entities;

public class Ruta
{
    private readonly List<VersionRuta> _versiones = new();
    private DateTimeOffset _fechaCreacion;

    public int Id { get; private set; }
    public string Nombre { get; private set; } = string.Empty;
    public DateTimeOffset FechaCreacion
    {
        get => _fechaCreacion;
        private set => _fechaCreacion = value.ToUniversalTime();
    }

    public EstadoRuta Estado { get; private set; } = EstadoRuta.Activa;
    public IReadOnlyCollection<VersionRuta> Versiones => _versiones.AsReadOnly();
    public IReadOnlyCollection<Asignacion> Asignaciones => Array.AsReadOnly(_versiones
        .SelectMany(version => version.Asignaciones)
        .ToArray());

    private Ruta()
    {
    }

    public static Ruta Crear(string nombre)
    {
        var ruta = new Ruta
        {
            Nombre = ValidarNombre(nombre),
            FechaCreacion = DateTimeOffset.UtcNow
        };

        return ruta;
    }

    public void ActualizarNombre(string nombre)
    {
        Nombre = ValidarNombre(nombre);
    }

    public VersionRuta CrearVersion(int numeroVersion, DateTimeOffset fechaCreacionUtc)
    {
        if (numeroVersion <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(numeroVersion), "El número de versión debe ser mayor que cero.");
        }

        if (_versiones.Any(version => version.NumeroVersion == numeroVersion))
        {
            throw new InvalidOperationException("El número de versión debe ser único dentro de la ruta.");
        }

        var version = new VersionRuta(this, numeroVersion, fechaCreacionUtc);
        _versiones.Add(version);
        return version;
    }

    public void Activar()
    {
        Estado = EstadoRuta.Activa;
    }

    public void Desactivar()
    {
        Estado = EstadoRuta.Inactiva;
    }

    private static string ValidarNombre(string nombre)
    {
        if (string.IsNullOrWhiteSpace(nombre))
        {
            throw new ArgumentException("El nombre es obligatorio.", nameof(nombre));
        }

        var nombreNormalizado = nombre.Trim();
        if (nombreNormalizado.Length > 150)
        {
            throw new ArgumentException("El nombre no puede exceder 150 caracteres.", nameof(nombre));
        }

        return nombreNormalizado;
    }
}

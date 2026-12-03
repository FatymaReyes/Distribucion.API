namespace Distribucion.Domain.Entities;

public class VersionRuta
{
    private readonly List<ParadaRuta> _paradas = new();
    private readonly List<Asignacion> _asignaciones = new();

    public int Id { get; private set; }
    public int RutaId { get; private set; }
    public Ruta Ruta { get; private set; }
    public int NumeroVersion { get; private set; }
    public DateTimeOffset FechaCreacionUtc { get; private set; }
    public IReadOnlyCollection<ParadaRuta> Paradas => _paradas.AsReadOnly();
    public IReadOnlyCollection<Asignacion> Asignaciones => _asignaciones.AsReadOnly();

    private VersionRuta()
    {
        Ruta = null!;
    }

    internal VersionRuta(Ruta ruta, int numeroVersion, DateTimeOffset fechaCreacionUtc)
    {
        Ruta = ruta;
        NumeroVersion = numeroVersion;
        FechaCreacionUtc = fechaCreacionUtc.ToUniversalTime();
    }

    public ParadaRuta AgregarParada(Tienda tienda, int orden)
    {
        ArgumentNullException.ThrowIfNull(tienda);

        if (_asignaciones.Count > 0)
        {
            throw new InvalidOperationException("No se pueden modificar las paradas de una versión que ya tiene asignaciones.");
        }

        if (!tienda.Activa)
        {
            throw new InvalidOperationException("No se pueden agregar tiendas inactivas a una versión de ruta.");
        }

        if (_paradas.Any(parada => ReferenceEquals(parada.Tienda, tienda) ||
                                   (parada.TiendaId != 0 && parada.TiendaId == tienda.Id)))
        {
            throw new InvalidOperationException("La tienda ya existe en esta versión de ruta.");
        }

        if (orden <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(orden), "El orden debe ser mayor que cero.");
        }

        if (_paradas.Any(parada => parada.Orden == orden))
        {
            throw new InvalidOperationException("El orden de la parada debe ser único dentro de la versión de ruta.");
        }

        var nuevaParada = new ParadaRuta(this, tienda, orden);
        _paradas.Add(nuevaParada);
        tienda.RegistrarParadaRuta(nuevaParada);

        return nuevaParada;
    }

    public Asignacion CrearAsignacion(Conductor conductor, Vehiculo vehiculo, DateTimeOffset fechaAsignacion)
    {
        return new Asignacion(conductor, vehiculo, this, fechaAsignacion);
    }

    internal void RegistrarAsignacion(Asignacion asignacion)
    {
        if (!ReferenceEquals(asignacion.VersionRuta, this))
        {
            throw new InvalidOperationException("La asignación debe pertenecer a esta versión de ruta.");
        }

        if (!_asignaciones.Contains(asignacion))
        {
            _asignaciones.Add(asignacion);
        }
    }
}

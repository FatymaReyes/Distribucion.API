namespace Distribucion.Domain.Entities;

public class ParadaRuta
{
    private readonly List<Visita> _visitas = new();

    public int Id { get; private set; }
    public int VersionRutaId { get; private set; }
    public VersionRuta VersionRuta { get; private set; }
    public int TiendaId { get; private set; }
    public Tienda Tienda { get; private set; }
    public int Orden { get; private set; }
    public string NombreTiendaSnapshot { get; private set; }
    public string DireccionTiendaSnapshot { get; private set; }
    public decimal LatitudTiendaSnapshot { get; private set; }
    public decimal LongitudTiendaSnapshot { get; private set; }
    public IReadOnlyCollection<Visita> Visitas => _visitas.AsReadOnly();

    private ParadaRuta()
    {
        VersionRuta = null!;
        Tienda = null!;
        NombreTiendaSnapshot = string.Empty;
        DireccionTiendaSnapshot = string.Empty;
    }

    internal ParadaRuta(VersionRuta versionRuta, Tienda tienda, int orden)
    {
        VersionRuta = versionRuta;
        Tienda = tienda;
        Orden = orden;
        NombreTiendaSnapshot = tienda.Nombre;
        DireccionTiendaSnapshot = tienda.Direccion;
        LatitudTiendaSnapshot = tienda.Latitud;
        LongitudTiendaSnapshot = tienda.Longitud;
    }

    internal void RegistrarVisita(Visita visita)
    {
        if (!ReferenceEquals(visita.ParadaRuta, this) ||
            !ReferenceEquals(visita.Asignacion.VersionRuta, VersionRuta))
        {
            throw new InvalidOperationException("La visita y la parada deben pertenecer a la misma versión de ruta.");
        }

        if (_visitas.Any(existing => ReferenceEquals(existing.Asignacion, visita.Asignacion) ||
                                     (existing.AsignacionId != 0 && existing.AsignacionId == visita.AsignacionId)))
        {
            throw new InvalidOperationException("Ya existe una visita para esta parada y asignación.");
        }

        _visitas.Add(visita);
    }
}

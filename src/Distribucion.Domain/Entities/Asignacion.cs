using Distribucion.Domain.Enums;

namespace Distribucion.Domain.Entities;

public class Asignacion
{
    private readonly List<Visita> _visitas = new();
    private readonly List<UbicacionGps> _ubicacionesGps = new();
    private DateTimeOffset _fechaAsignacion;

    public int Id { get; private set; }
    public int ConductorId { get; private set; }
    public Conductor Conductor { get; private set; }
    public int VehiculoId { get; private set; }
    public Vehiculo Vehiculo { get; private set; }
    public int VersionRutaId { get; private set; }
    public VersionRuta VersionRuta { get; private set; }
    public byte[] RowVersion { get; private set; } = Array.Empty<byte>();
    public DateTimeOffset FechaAsignacion
    {
        get => _fechaAsignacion;
        private set => _fechaAsignacion = value.ToUniversalTime();
    }

    public EstadoAsignacion Estado { get; private set; } = EstadoAsignacion.Pendiente;
    public DateTimeOffset? FechaHoraInicioUtc { get; private set; }
    public DateTimeOffset? FechaHoraFinUtc { get; private set; }
    public IReadOnlyCollection<Visita> Visitas => _visitas.AsReadOnly();
    public IReadOnlyCollection<UbicacionGps> UbicacionesGps => _ubicacionesGps.AsReadOnly();

    private Asignacion()
    {
        Conductor = null!;
        Vehiculo = null!;
        VersionRuta = null!;
    }

    internal Asignacion(Conductor conductor, Vehiculo vehiculo, VersionRuta versionRuta, DateTimeOffset fechaAsignacion)
    {
        ArgumentNullException.ThrowIfNull(conductor);
        ArgumentNullException.ThrowIfNull(vehiculo);
        ArgumentNullException.ThrowIfNull(versionRuta);

        if (!conductor.Activo)
        {
            throw new InvalidOperationException("No se puede asignar un conductor inactivo.");
        }

        if (!vehiculo.Activo)
        {
            throw new InvalidOperationException("No se puede asignar un vehículo inactivo.");
        }

        if (versionRuta.Ruta.Estado != EstadoRuta.Activa)
        {
            throw new InvalidOperationException("No se puede asignar una ruta inactiva.");
        }

        if (versionRuta.Paradas.Count == 0)
        {
            throw new InvalidOperationException("No se puede asignar una versión de ruta sin paradas.");
        }

        Conductor = conductor;
        Vehiculo = vehiculo;
        VersionRuta = versionRuta;
        FechaAsignacion = fechaAsignacion;

        foreach (var parada in versionRuta.Paradas)
        {
            RegistrarVisita(new Visita(this, parada));
        }

        versionRuta.RegistrarAsignacion(this);
        conductor.RegistrarAsignacion(this);
        vehiculo.RegistrarAsignacion(this);
    }

    public void Iniciar(DateTimeOffset fechaHoraInicioUtc)
    {
        ExigirEstado(EstadoAsignacion.Pendiente);
        FechaHoraInicioUtc = fechaHoraInicioUtc.ToUniversalTime();
        Estado = EstadoAsignacion.EnCurso;
    }

    public void Completar(DateTimeOffset fechaHoraFinUtc)
    {
        ExigirEstado(EstadoAsignacion.EnCurso);

        if (_visitas.Any(visita => !visita.EsFinal))
        {
            throw new InvalidOperationException("No se puede completar la asignación mientras haya visitas abiertas.");
        }

        FechaHoraFinUtc = fechaHoraFinUtc.ToUniversalTime();
        Estado = EstadoAsignacion.Completada;
    }

    public void Cancelar(DateTimeOffset fechaHoraFinUtc, string? comentario = null)
    {
        if (Estado != EstadoAsignacion.Pendiente && Estado != EstadoAsignacion.EnCurso)
        {
            throw new InvalidOperationException("Solo se puede cancelar una asignación pendiente o en curso.");
        }

        var hayVisitasEnCurso = _visitas.Any(visita => visita.Estado == EstadoVisita.EnCamino ||
                                                       visita.Estado == EstadoVisita.EnSitio);
        if (hayVisitasEnCurso && string.IsNullOrWhiteSpace(comentario))
        {
            throw new ArgumentException("Se requiere un comentario para cerrar visitas en curso al cancelar.", nameof(comentario));
        }

        var fechaUtc = fechaHoraFinUtc.ToUniversalTime();
        foreach (var visita in _visitas)
        {
            if (visita.Estado == EstadoVisita.Pendiente)
            {
                visita.Cancelar(fechaUtc);
            }
            else if (visita.Estado == EstadoVisita.EnCamino || visita.Estado == EstadoVisita.EnSitio)
            {
                visita.MarcarNoCompletada(comentario!, fechaUtc);
            }
        }

        FechaHoraFinUtc = fechaUtc;
        Estado = EstadoAsignacion.Cancelada;
    }

    internal void RegistrarVisita(Visita visita)
    {
        if (!ReferenceEquals(visita.Asignacion, this) || !ReferenceEquals(visita.ParadaRuta.VersionRuta, VersionRuta))
        {
            throw new InvalidOperationException("La visita debe corresponder a una parada de la versión asignada.");
        }

        if (_visitas.Any(existing => ReferenceEquals(existing.ParadaRuta, visita.ParadaRuta) ||
                                     (existing.ParadaRutaId != 0 && existing.ParadaRutaId == visita.ParadaRutaId)))
        {
            throw new InvalidOperationException("Ya existe una visita para esta parada y asignación.");
        }

        visita.ParadaRuta.RegistrarVisita(visita);
        _visitas.Add(visita);
    }

    private void ExigirEstado(EstadoAsignacion estadoEsperado)
    {
        if (Estado != estadoEsperado)
        {
            throw new InvalidOperationException($"La transición requiere que la asignación esté en estado {estadoEsperado}.");
        }
    }
}

using Distribucion.Domain.Enums;

namespace Distribucion.Domain.Entities;

public class Visita
{
    public int Id { get; private set; }
    public int AsignacionId { get; private set; }
    public Asignacion Asignacion { get; private set; }
    public int ParadaRutaId { get; private set; }
    public ParadaRuta ParadaRuta { get; private set; }
    public byte[] RowVersion { get; private set; } = Array.Empty<byte>();
    public EstadoVisita Estado { get; private set; } = EstadoVisita.Pendiente;
    public DateTimeOffset? FechaHoraLlegadaUtc { get; private set; }
    public DateTimeOffset? FechaHoraFinalizacionUtc { get; private set; }
    public string? Comentario { get; private set; }
    internal bool EsFinal => Estado == EstadoVisita.Completada ||
                             Estado == EstadoVisita.NoCompletada ||
                             Estado == EstadoVisita.Cancelada;

    private Visita()
    {
        Asignacion = null!;
        ParadaRuta = null!;
    }

    internal Visita(Asignacion asignacion, ParadaRuta paradaRuta)
    {
        Asignacion = asignacion;
        ParadaRuta = paradaRuta;
    }

    public void IniciarTraslado()
    {
        ExigirAsignacionEnCurso();
        ExigirEstado(EstadoVisita.Pendiente);
        Estado = EstadoVisita.EnCamino;
    }

    public void RegistrarLlegada(DateTimeOffset fechaHoraLlegadaUtc)
    {
        ExigirAsignacionEnCurso();
        ExigirEstado(EstadoVisita.EnCamino);
        FechaHoraLlegadaUtc = fechaHoraLlegadaUtc.ToUniversalTime();
        Estado = EstadoVisita.EnSitio;
    }

    public void Completar(DateTimeOffset fechaHoraFinalizacionUtc)
    {
        ExigirAsignacionEnCurso();
        ExigirEstado(EstadoVisita.EnSitio);
        FechaHoraFinalizacionUtc = fechaHoraFinalizacionUtc.ToUniversalTime();
        Estado = EstadoVisita.Completada;
    }

    public void MarcarNoCompletada(string comentario, DateTimeOffset fechaHoraFinalizacionUtc)
    {
        ExigirAsignacionEnCurso();

        if (Estado != EstadoVisita.EnCamino && Estado != EstadoVisita.EnSitio)
        {
            throw new InvalidOperationException("Solo se puede marcar como no completada una visita en curso.");
        }

        if (string.IsNullOrWhiteSpace(comentario))
        {
            throw new ArgumentException("Se requiere un comentario para una visita no completada.", nameof(comentario));
        }

        var comentarioNormalizado = comentario.Trim();
        if (comentarioNormalizado.Length > 2000)
        {
            throw new ArgumentException("El comentario no puede exceder 2000 caracteres.", nameof(comentario));
        }

        Comentario = comentarioNormalizado;
        FechaHoraFinalizacionUtc = fechaHoraFinalizacionUtc.ToUniversalTime();
        Estado = EstadoVisita.NoCompletada;
    }

    internal void Cancelar(DateTimeOffset fechaHoraFinalizacionUtc)
    {
        ExigirEstado(EstadoVisita.Pendiente);
        FechaHoraFinalizacionUtc = fechaHoraFinalizacionUtc.ToUniversalTime();
        Estado = EstadoVisita.Cancelada;
    }

    private void ExigirEstado(EstadoVisita estadoEsperado)
    {
        if (Estado != estadoEsperado)
        {
            throw new InvalidOperationException($"La transición requiere que la visita esté en estado {estadoEsperado}.");
        }
    }

    private void ExigirAsignacionEnCurso()
    {
        if (Asignacion.Estado != EstadoAsignacion.EnCurso)
        {
            throw new InvalidOperationException("La asignación debe estar en curso para modificar una visita.");
        }
    }
}

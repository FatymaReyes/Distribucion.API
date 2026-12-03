namespace Distribucion.Domain.Entities;

/// <summary>Historial GPS conservado durante 30 días; su depuración automática se implementará posteriormente.</summary>
public class UbicacionGps
{
    public int Id { get; private set; }
    public int AsignacionId { get; private set; }
    public Asignacion Asignacion { get; private set; }
    public Guid IdentificadorPuntoDispositivo { get; private set; }
    public decimal Latitud { get; private set; }
    public decimal Longitud { get; private set; }
    public decimal PrecisionMetros { get; private set; }
    public decimal? VelocidadMetrosPorSegundo { get; private set; }
    public DateTimeOffset FechaCapturaUtc { get; private set; }
    public DateTimeOffset FechaRecepcionUtc { get; private set; }

    private UbicacionGps()
    {
        Asignacion = null!;
    }

    private UbicacionGps(
        Asignacion asignacion,
        Guid identificadorPuntoDispositivo,
        decimal latitud,
        decimal longitud,
        decimal precisionMetros,
        decimal? velocidadMetrosPorSegundo,
        DateTimeOffset fechaCapturaUtc,
        DateTimeOffset fechaRecepcionUtc)
    {
        Asignacion = asignacion;
        AsignacionId = asignacion.Id;
        IdentificadorPuntoDispositivo = identificadorPuntoDispositivo;
        Latitud = latitud;
        Longitud = longitud;
        PrecisionMetros = precisionMetros;
        VelocidadMetrosPorSegundo = velocidadMetrosPorSegundo;
        FechaCapturaUtc = fechaCapturaUtc.ToUniversalTime();
        FechaRecepcionUtc = fechaRecepcionUtc.ToUniversalTime();
    }

    public static UbicacionGps Crear(
        Asignacion asignacion,
        Guid identificadorPuntoDispositivo,
        decimal latitud,
        decimal longitud,
        decimal precisionMetros,
        decimal? velocidadMetrosPorSegundo,
        DateTimeOffset fechaCapturaUtc,
        DateTimeOffset fechaRecepcionUtc)
    {
        ArgumentNullException.ThrowIfNull(asignacion);

        if (identificadorPuntoDispositivo == Guid.Empty)
        {
            throw new ArgumentException("El identificador del punto GPS es obligatorio.", nameof(identificadorPuntoDispositivo));
        }

        ValidarCoordenada(latitud, nameof(latitud), -90m, 90m);
        ValidarCoordenada(longitud, nameof(longitud), -180m, 180m);
        ValidarPrecision(precisionMetros);

        if (velocidadMetrosPorSegundo.HasValue)
        {
            ValidarVelocidad(velocidadMetrosPorSegundo.Value);
        }

        return new UbicacionGps(
            asignacion,
            identificadorPuntoDispositivo,
            latitud,
            longitud,
            precisionMetros,
            velocidadMetrosPorSegundo,
            fechaCapturaUtc,
            fechaRecepcionUtc);
    }

    private static void ValidarCoordenada(decimal valor, string nombre, decimal minimo, decimal maximo)
    {
        if (valor < minimo || valor > maximo || decimal.Round(valor, 6) != valor)
        {
            throw new ArgumentOutOfRangeException(
                nombre,
                $"La coordenada debe estar entre {minimo} y {maximo} y tener como máximo seis decimales.");
        }
    }

    private static void ValidarPrecision(decimal precisionMetros)
    {
        if (precisionMetros < 0 || precisionMetros > 999999.99m || decimal.Round(precisionMetros, 2) != precisionMetros)
        {
            throw new ArgumentOutOfRangeException(
                nameof(precisionMetros),
                "La precisión debe estar entre 0 y 999999.99 metros y tener como máximo dos decimales.");
        }
    }

    private static void ValidarVelocidad(decimal velocidadMetrosPorSegundo)
    {
        if (velocidadMetrosPorSegundo < 0 ||
            velocidadMetrosPorSegundo > 99999.999m ||
            decimal.Round(velocidadMetrosPorSegundo, 3) != velocidadMetrosPorSegundo)
        {
            throw new ArgumentOutOfRangeException(
                nameof(velocidadMetrosPorSegundo),
                "La velocidad debe estar entre 0 y 99999.999 metros por segundo y tener como máximo tres decimales.");
        }
    }
}

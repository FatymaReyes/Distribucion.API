namespace Distribucion.Domain.Entities;

public class Tienda
{
    private readonly List<ParadaRuta> _paradasRuta = new();

    public int Id { get; private set; }
    public string Nombre { get; private set; } = string.Empty;
    public string Direccion { get; private set; } = string.Empty;
    public decimal Latitud { get; private set; }
    public decimal Longitud { get; private set; }
    public bool Activa { get; private set; }
    public IReadOnlyCollection<ParadaRuta> ParadasRuta => _paradasRuta.AsReadOnly();

    private Tienda()
    {
    }

    public static Tienda Crear(string nombre, string direccion, decimal latitud, decimal longitud)
    {
        var tienda = new Tienda();
        tienda.ActualizarDatos(nombre, direccion, latitud, longitud);
        tienda.Activar();
        return tienda;
    }

    public void ActualizarDatos(string nombre, string direccion, decimal latitud, decimal longitud)
    {
        var nombreValidado = ValidarTexto(nombre, nameof(nombre), 150);
        var direccionValidada = ValidarTexto(direccion, nameof(direccion), 500);
        ValidarCoordenadas(latitud, longitud);

        Nombre = nombreValidado;
        Direccion = direccionValidada;
        Latitud = latitud;
        Longitud = longitud;
    }

    public void Activar()
    {
        Activa = true;
    }

    public void Desactivar()
    {
        Activa = false;
    }

    internal void RegistrarParadaRuta(ParadaRuta paradaRuta)
    {
        if (!_paradasRuta.Contains(paradaRuta))
        {
            _paradasRuta.Add(paradaRuta);
        }
    }

    private static string ValidarTexto(string valor, string nombrePropiedad, int longitudMaxima)
    {
        if (string.IsNullOrWhiteSpace(valor))
        {
            throw new ArgumentException($"{nombrePropiedad} es obligatorio.", nombrePropiedad);
        }

        var valorNormalizado = valor.Trim();
        if (valorNormalizado.Length > longitudMaxima)
        {
            throw new ArgumentException($"{nombrePropiedad} no puede exceder {longitudMaxima} caracteres.", nombrePropiedad);
        }

        return valorNormalizado;
    }

    private static void ValidarCoordenadas(decimal latitud, decimal longitud)
    {
        if (latitud is < -90 or > 90)
        {
            throw new ArgumentOutOfRangeException(nameof(latitud), "La latitud debe estar entre -90 y 90.");
        }

        if (longitud is < -180 or > 180)
        {
            throw new ArgumentOutOfRangeException(nameof(longitud), "La longitud debe estar entre -180 y 180.");
        }
    }
}

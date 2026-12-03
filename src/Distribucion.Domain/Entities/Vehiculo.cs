namespace Distribucion.Domain.Entities;

public class Vehiculo
{
    private readonly List<Asignacion> _asignaciones = new();

    public int Id { get; private set; }
    public string Marca { get; private set; } = string.Empty;
    public string Modelo { get; private set; } = string.Empty;
    public string Placas { get; private set; } = string.Empty;
    public decimal CapacidadCarga { get; private set; }
    public bool Activo { get; private set; }
    public IReadOnlyCollection<Asignacion> Asignaciones => _asignaciones.AsReadOnly();

    private Vehiculo()
    {
    }

    public static Vehiculo Crear(string marca, string modelo, string placas, decimal capacidadCarga)
    {
        var vehiculo = new Vehiculo();
        vehiculo.ActualizarDatos(marca, modelo, placas, capacidadCarga);
        vehiculo.Activar();
        return vehiculo;
    }

    public void ActualizarDatos(string marca, string modelo, string placas, decimal capacidadCarga)
    {
        var marcaValidada = ValidarTexto(marca, nameof(marca), 100);
        var modeloValidado = ValidarTexto(modelo, nameof(modelo), 100);
        var placasValidadas = ValidarTexto(placas, nameof(placas), 20);
        ValidarCapacidadCarga(capacidadCarga);

        Marca = marcaValidada;
        Modelo = modeloValidado;
        Placas = placasValidadas;
        CapacidadCarga = capacidadCarga;
    }

    public void Activar()
    {
        Activo = true;
    }

    public void Desactivar()
    {
        Activo = false;
    }

    internal void RegistrarAsignacion(Asignacion asignacion)
    {
        if (!_asignaciones.Contains(asignacion))
        {
            _asignaciones.Add(asignacion);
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

    private static void ValidarCapacidadCarga(decimal capacidadCarga)
    {
        if (capacidadCarga < 0.001m || capacidadCarga > 999999999.999m)
        {
            throw new ArgumentOutOfRangeException(
                nameof(capacidadCarga),
                "La capacidad de carga debe estar entre 0.001 y 999999999.999 kg.");
        }

        if (decimal.Round(capacidadCarga, 3) != capacidadCarga)
        {
            throw new ArgumentOutOfRangeException(
                nameof(capacidadCarga),
                "La capacidad de carga no puede tener más de tres decimales.");
        }
    }
}

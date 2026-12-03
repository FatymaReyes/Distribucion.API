namespace Distribucion.Domain.Entities;

public class Conductor
{
    private readonly List<Asignacion> _asignaciones = new();

    public int Id { get; private set; }
    public string Nombre { get; private set; } = string.Empty;
    public string Apellidos { get; private set; } = string.Empty;
    public string Telefono { get; private set; } = string.Empty;
    public string Correo { get; private set; } = string.Empty;
    public bool Activo { get; private set; }
    public IReadOnlyCollection<Asignacion> Asignaciones => _asignaciones.AsReadOnly();

    private Conductor()
    {
    }

    public static Conductor Crear(string nombre, string apellidos, string telefono, string correo)
    {
        var conductor = new Conductor();
        conductor.ActualizarDatos(nombre, apellidos, telefono, correo);
        conductor.Activo = true;
        return conductor;
    }

    public void ActualizarDatos(string nombre, string apellidos, string telefono, string correo)
    {
        Nombre = ValidarTexto(nombre, nameof(nombre), 100);
        Apellidos = ValidarTexto(apellidos, nameof(apellidos), 150);
        Telefono = ValidarTexto(telefono, nameof(telefono), 30);
        Correo = ValidarTexto(correo, nameof(correo), 254);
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
}

namespace Distribucion.Infrastructure.Identity;

internal static class DistribucionRoles
{
    public const string Conductor = "Conductor";
    public const string Administrador = "Administrador";

    public static IReadOnlyList<string> Iniciales { get; } = [Conductor, Administrador];
}

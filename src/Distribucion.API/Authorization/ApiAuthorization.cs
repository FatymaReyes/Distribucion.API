using System.Globalization;
using System.Security.Claims;

namespace Distribucion.API.Authorization;

internal static class ApiAuthorization
{
    public const string AdministradorRole = "Administrador";
    public const string ConductorRole = "Conductor";
    public const string AssignmentReaderRoles = AdministradorRole + "," + ConductorRole;

    public static bool TryGetConductorId(ClaimsPrincipal principal, out int conductorId)
    {
        ArgumentNullException.ThrowIfNull(principal);

        var claims = principal.FindAll("conductor_id").ToArray();
        if (claims.Length == 1 &&
            int.TryParse(claims[0].Value, NumberStyles.None, CultureInfo.InvariantCulture, out conductorId) &&
            conductorId > 0)
        {
            return true;
        }

        conductorId = 0;
        return false;
    }
}
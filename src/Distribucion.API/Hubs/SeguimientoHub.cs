using Distribucion.API.Authorization;
using Distribucion.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Distribucion.API.Hubs;

[Authorize]
public sealed class SeguimientoHub : Hub
{
    public const string Route = "/hubs/seguimiento";
    private readonly ISeguimientoGpsAccessService _accessService;
    private readonly SeguimientoConnectionRegistry _connectionRegistry;

    public SeguimientoHub(
        ISeguimientoGpsAccessService accessService,
        SeguimientoConnectionRegistry connectionRegistry)
    {
        _accessService = accessService;
        _connectionRegistry = connectionRegistry;
    }

    public override async Task OnConnectedAsync()
    {
        var sessionClaims = Context.User?.FindAll("sid").ToArray() ?? [];
        if (sessionClaims.Length != 1 || !Guid.TryParseExact(sessionClaims[0].Value, "N", out var familyId) ||
            !await _connectionRegistry.RegisterConnectionAsync(
                Context.ConnectionId,
                familyId,
                Context.ConnectionAborted))
        {
            Context.Abort();
            return;
        }

        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        await _connectionRegistry.RemoveConnectionAsync(Context.ConnectionId, CancellationToken.None);
        await base.OnDisconnectedAsync(exception);
    }

    public async Task UnirseAsignacion(int asignacionId)
    {
        var principal = Context.User;
        if (principal is null || asignacionId <= 0)
        {
            throw new HubException("No autorizado para acceder a esta asignación.");
        }

        var esAdministrador = principal.IsInRole(ApiAuthorization.AdministradorRole);
        var esConductor = principal.IsInRole(ApiAuthorization.ConductorRole);
        int? conductorId = null;
        if (esConductor)
        {
            if (!ApiAuthorization.TryGetConductorId(principal, out var claimConductorId))
            {
                throw new HubException("No autorizado para acceder a esta asignación.");
            }

            conductorId = claimConductorId;
        }

        if (!esAdministrador && !esConductor)
        {
            throw new HubException("No autorizado para acceder a esta asignación.");
        }

        var puedeAcceder = await _accessService.PuedeAccederAsync(
            asignacionId,
            esAdministrador,
            conductorId,
            Context.ConnectionAborted);
        if (!puedeAcceder)
        {
            throw new HubException("No autorizado para acceder a esta asignación.");
        }

        var joined = await _connectionRegistry.JoinAssignmentAsync(
            Context.ConnectionId,
            asignacionId,
            () => Groups.AddToGroupAsync(
                Context.ConnectionId,
                NombreGrupoAsignacion(asignacionId),
                Context.ConnectionAborted),
            Context.ConnectionAborted);
        if (!joined)
        {
            Context.Abort();
            throw new HubException("La sesión ya no está activa.");
        }
    }

    public Task SalirAsignacion(int asignacionId)
    {
        if (asignacionId <= 0)
        {
            throw new HubException("La asignación no es válida.");
        }

        return _connectionRegistry.LeaveAssignmentAsync(
            Context.ConnectionId,
            asignacionId,
            () => Groups.RemoveFromGroupAsync(
                Context.ConnectionId,
                NombreGrupoAsignacion(asignacionId),
                Context.ConnectionAborted),
            Context.ConnectionAborted);
    }

    public static string NombreGrupoAsignacion(int asignacionId) => $"asignacion:{asignacionId}";
}

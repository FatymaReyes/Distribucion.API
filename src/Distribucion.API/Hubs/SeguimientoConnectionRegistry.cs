using Distribucion.API.Authentication;
using Distribucion.Application.Interfaces;
using Microsoft.AspNetCore.SignalR;

namespace Distribucion.API.Hubs;

public sealed class SeguimientoConnectionRegistry : IAuthenticationSessionRevocationNotifier
{
    private static readonly TimeSpan RevokedFamilyRetention =
        TimeSpan.FromMinutes(JwtAccessTokenLifetimeValidator.MaximumLifetimeMinutes + 1);
    private readonly SemaphoreSlim _synchronization = new(1, 1);
    private readonly Dictionary<string, ConnectionState> _connections = new(StringComparer.Ordinal);
    private readonly Dictionary<Guid, DateTimeOffset> _revokedFamilies = [];
    private readonly IHubContext<SeguimientoHub> _hubContext;
    private readonly TimeProvider _timeProvider;

    public SeguimientoConnectionRegistry(
        IHubContext<SeguimientoHub> hubContext,
        TimeProvider timeProvider)
    {
        _hubContext = hubContext;
        _timeProvider = timeProvider;
    }

    public async Task<bool> RegisterConnectionAsync(
        string connectionId,
        Guid familyId,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionId);
        if (familyId == Guid.Empty)
        {
            return false;
        }

        await _synchronization.WaitAsync(cancellationToken);
        try
        {
            RemoveExpiredRevocations();
            if (_revokedFamilies.ContainsKey(familyId))
            {
                return false;
            }

            _connections[connectionId] = new ConnectionState(familyId);
            return true;
        }
        finally
        {
            _synchronization.Release();
        }
    }

    public async Task<bool> JoinAssignmentAsync(
        string connectionId,
        int assignmentId,
        Func<Task> addToGroup,
        CancellationToken cancellationToken)
    {
        await _synchronization.WaitAsync(cancellationToken);
        try
        {
            if (!_connections.TryGetValue(connectionId, out var connection) ||
                connection.Revoked ||
                _revokedFamilies.ContainsKey(connection.FamilyId))
            {
                return false;
            }

            await addToGroup();
            connection.AssignmentIds.Add(assignmentId);
            return true;
        }
        finally
        {
            _synchronization.Release();
        }
    }

    public async Task LeaveAssignmentAsync(
        string connectionId,
        int assignmentId,
        Func<Task> removeFromGroup,
        CancellationToken cancellationToken)
    {
        await _synchronization.WaitAsync(cancellationToken);
        try
        {
            if (_connections.TryGetValue(connectionId, out var connection) &&
                connection.AssignmentIds.Contains(assignmentId))
            {
                await removeFromGroup();
                connection.AssignmentIds.Remove(assignmentId);
            }
        }
        finally
        {
            _synchronization.Release();
        }
    }

    public async Task RemoveConnectionAsync(string connectionId, CancellationToken cancellationToken)
    {
        await _synchronization.WaitAsync(cancellationToken);
        try
        {
            _connections.Remove(connectionId);
        }
        finally
        {
            _synchronization.Release();
        }
    }

    public async Task RevokeFamilyAsync(Guid familyId, CancellationToken cancellationToken)
    {
        if (familyId == Guid.Empty)
        {
            throw new ArgumentException("La familia de sesión no es válida.", nameof(familyId));
        }

        await _synchronization.WaitAsync(cancellationToken);
        try
        {
            var now = _timeProvider.GetUtcNow();
            RemoveExpiredRevocations(now);
            _revokedFamilies[familyId] = now + RevokedFamilyRetention;

            foreach (var (connectionId, connection) in _connections)
            {
                if (connection.FamilyId != familyId)
                {
                    continue;
                }

                connection.Revoked = true;
                foreach (var assignmentId in connection.AssignmentIds)
                {
                    await _hubContext.Groups.RemoveFromGroupAsync(
                        connectionId,
                        SeguimientoHub.NombreGrupoAsignacion(assignmentId),
                        cancellationToken);
                }

                connection.AssignmentIds.Clear();
                await _hubContext.Clients.Client(connectionId)
                    .SendAsync("SesionRevocada", cancellationToken);
            }
        }
        finally
        {
            _synchronization.Release();
        }
    }

    private void RemoveExpiredRevocations(DateTimeOffset? now = null)
    {
        var currentTime = now ?? _timeProvider.GetUtcNow();
        var expiredFamilyIds = _revokedFamilies
            .Where(item => item.Value <= currentTime)
            .Select(item => item.Key)
            .ToArray();
        foreach (var familyId in expiredFamilyIds)
        {
            _revokedFamilies.Remove(familyId);
        }
    }

    private sealed class ConnectionState(Guid familyId)
    {
        public Guid FamilyId { get; } = familyId;
        public HashSet<int> AssignmentIds { get; } = [];
        public bool Revoked { get; set; }
    }
}

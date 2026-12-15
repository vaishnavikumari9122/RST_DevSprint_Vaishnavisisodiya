using System.Collections.Concurrent;

namespace ExamSphere.Api.Services;

public sealed record LiveAttemptConnection(string ConnectionId, Guid StudentId, int ExamId, Guid AttemptId, DateTime LastSeenUtc);

/// <summary>Short-lived SignalR presence only; exam answers and activity history remain in PostgreSQL.</summary>
public sealed class ExamPresence
{
    private readonly ConcurrentDictionary<string, LiveAttemptConnection> _connections = new();

    public void Connect(string connectionId, Guid studentId, int examId, Guid attemptId) =>
        _connections[connectionId] = new(connectionId, studentId, examId, attemptId, DateTime.UtcNow);

    public LiveAttemptConnection? Disconnect(string connectionId) =>
        _connections.TryRemove(connectionId, out var connection) ? connection : null;

    public bool Heartbeat(string connectionId)
    {
        if (!_connections.TryGetValue(connectionId, out var connection)) return false;
        _connections[connectionId] = connection with { LastSeenUtc = DateTime.UtcNow };
        return true;
    }

    public bool IsOnline(Guid attemptId) => _connections.Values.Any(x => x.AttemptId == attemptId && DateTime.UtcNow - x.LastSeenUtc < TimeSpan.FromSeconds(45));
    public bool HasOtherConnection(Guid attemptId, string excludedConnectionId) => _connections.Values.Any(x => x.AttemptId == attemptId && x.ConnectionId != excludedConnectionId && DateTime.UtcNow - x.LastSeenUtc < TimeSpan.FromSeconds(45));
}

using System.Collections.Concurrent;
using System.Net.WebSockets;
using game_vs_backend.Common.Contracts;

namespace game_vs_backend.Common.WebSockets;

public class WebSocketConnectionManager
{
    private readonly ConcurrentDictionary<int, WebSocketConnection>
        _connections = new();

    public bool AddConnection(
        int accountId,
        WebSocketConnection connection)
    {
        return _connections.TryAdd(accountId, connection);
    }

    public bool RemoveConnection(int accountId)
    {
        return _connections.TryRemove(accountId, out _);
    }

    public WebSocketConnection? GetConnection(int accountId)
    {
        _connections.TryGetValue(accountId, out var connection);
        return connection;
    }
    
    public async Task<bool> TrySendAsync<T>(
        int accountId,
        WebSocketMessage<T> message,
        CancellationToken cancellationToken = default)
    {
        var connection = GetConnection(accountId);

        if (connection == null)
            return false;

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(
            cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(5));

        try
        {
            if (connection.Socket.State != WebSocketState.Open)
                return false;

            await connection.SendAsync(message, timeout.Token);

            return true;
        }
        catch (Exception exception) when (
            exception is WebSocketException
                or OperationCanceledException
                or ObjectDisposedException)
        {
            return false;
        }
    }
}

using System.Collections.Concurrent;
using System.Net.WebSockets;
using game_vs_backend.Common.Contracts;

namespace game_vs_backend.Common.WebSockets;

/// <summary>
/// 管理用户的 WebSocket 连接并提供消息推送入口。
/// </summary>
public class WebSocketConnectionManager
{
    private readonly ConcurrentDictionary<int, WebSocketConnection>
        _connections = new();

    /// <summary>
    /// 登记账号的 WebSocket 连接。
    /// </summary>
    public bool AddConnection(
        int accountId,
        WebSocketConnection connection)
    {
        return _connections.TryAdd(accountId, connection);
    }

    /// <summary>
    /// 移除账号对应的连接记录。
    /// </summary>
    public bool RemoveConnection(int accountId)
    {
        return _connections.TryRemove(accountId, out _);
    }

    /// <summary>
    /// 查询账号当前登记的连接。
    /// </summary>
    public WebSocketConnection? GetConnection(int accountId)
    {
        _connections.TryGetValue(accountId, out var connection);
        return connection;
    }
    
    /// <summary>
    /// 尝试向指定账号的连接发送消息。
    /// </summary>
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

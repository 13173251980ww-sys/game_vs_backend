using System.Net.WebSockets;
using game_vs_backend.Common.Authentication;
using System.Text.Json;
using game_vs_backend.Common.Contracts;

namespace game_vs_backend.Common.WebSockets;

public static class WebSocketEndpoints
{
    public static void MapWebSocketEndpoints(this WebApplication app)
    {
        app.Map("/ws", HandleConnection).RequireAuthorization();
    }

    private static async Task HandleConnection(
        HttpContext context,
        CurrentUser currentUser,
        WebSocketConnectionManager connectionManager)
    {
        if (!context.WebSockets.IsWebSocketRequest)
        {
            context.Response.StatusCode = 400;
            return;
        }

        //建立连接
        using var socket = await context.WebSockets.AcceptWebSocketAsync();

        var accountId = currentUser.AccountId;
        var connection = new WebSocketConnection(socket);

        if (!connectionManager.AddConnection(accountId, connection))
        {
            await socket.CloseAsync(
                WebSocketCloseStatus.PolicyViolation,
                "该账号已有连接",
                context.RequestAborted);

            return;
        }

        //开启心跳定时重连
        using var heartbeatTimeout = CancellationTokenSource.CreateLinkedTokenSource(context.RequestAborted);
        heartbeatTimeout.CancelAfter(TimeSpan.FromSeconds(60));
        
        try
        {
            while (socket.State == WebSocketState.Open)
            {
                //接收信息
                var request = await connection.ReceiveAsync<JsonElement>(
                    heartbeatTimeout.Token);

                if (request == null)
                    break;

                if (string.IsNullOrWhiteSpace(request.Type))
                {
                    Console.WriteLine("消息缺少 Type");
                    continue;
                }

                switch (request.Type)
                {
                    case "system.ping":
                    {
                        //重置心跳超时
                        heartbeatTimeout.CancelAfter(TimeSpan.FromSeconds(60));

                        var message = new WebSocketMessage<object>
                        {
                            Type = "system.pong",
                            RequestId = request.RequestId,
                            Payload = new { }
                        };
                        
                        //回复心跳消息
                        await connection.SendAsync(message, heartbeatTimeout.Token);

                        break;
                    }
                }
            }
        }
        catch (OperationCanceledException)
            when (heartbeatTimeout.IsCancellationRequested)
        {
            if (!context.RequestAborted.IsCancellationRequested)
            {
                Console.WriteLine($"账号 {accountId} 心跳超时");
            }

            // 立即终止连接，不等待关闭握手
            socket.Abort();
        }
        finally
        {
            connectionManager.RemoveConnection(accountId);
        }
    }
}

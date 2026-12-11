using System.Net.WebSockets;
using game_vs_backend.Common.Authentication;
using System.Text.Json;
using game_vs_backend.Common.Contracts;
using game_vs_backend.Features.Room;
using game_vs_backend.Features.Rooms.DTO;

namespace game_vs_backend.Common.WebSockets;

/// <summary>
/// 处理 WebSocket 连接及客户端实时消息。
/// </summary>
public static class WebSocketEndpoints
{
    /// <summary>
    /// 注册 WebSocket 服务入口。
    /// </summary>
    public static void MapWebSocketEndpoints(this WebApplication app)
    {
        app.Map("/ws", HandleConnection).RequireAuthorization();
    }

    /// <summary>
    /// 处理用户连接及实时消息接收。
    /// </summary>
    private static async Task HandleConnection(
        HttpContext context,
        CurrentUser currentUser,
        WebSocketConnectionManager connectionManager,
        IServiceScopeFactory scopeFactory)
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
                            Payload = new { }
                        };
                        
                        //回复心跳消息
                        await connection.SendAsync(message, heartbeatTimeout.Token);

                        break;
                    }
                    case "room.chat.send":
                    {
                        SendRoomChatRequest? chatRequest;

                        try
                        {
                            chatRequest = request.Payload
                                .Deserialize<SendRoomChatRequest>(
                                    new JsonSerializerOptions(JsonSerializerDefaults.Web));
                        }
                        catch (JsonException)
                        {
                            await connection.SendAsync(
                                new WebSocketMessage<string>
                                {
                                    Type = "room.chat.error",
                                    Payload = "聊天消息格式不正确"
                                },
                                heartbeatTimeout.Token);

                            break;
                        }

                        if (chatRequest == null)
                        {
                            await connection.SendAsync(
                                new WebSocketMessage<string>
                                {
                                    Type = "room.chat.error",
                                    Payload = "聊天消息不能为空"
                                },
                                heartbeatTimeout.Token);

                            break;
                        }

                        await using var scope = scopeFactory.CreateAsyncScope();

                        var roomService = scope.ServiceProvider
                            .GetRequiredService<RoomService>();

                        bool sent = await roomService.SendChatAsync(
                            accountId,
                            chatRequest,
                            heartbeatTimeout.Token);

                        if (!sent)
                        {
                            await connection.SendAsync(
                                new WebSocketMessage<string>
                                {
                                    Type = "room.chat.error",
                                    Payload = "发送失败：请确认房间成员身份，消息长度应为 1～200 个字符"
                                },
                                heartbeatTimeout.Token);
                        }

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

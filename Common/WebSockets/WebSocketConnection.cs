using System.Net.WebSockets;
using System.Text.Json;
using System.Text;
using game_vs_backend.Common.Contracts;

namespace game_vs_backend.Common.WebSockets;

/// <summary>
/// 封装单个 WebSocket 连接的收发与生命周期。
/// </summary>
public class WebSocketConnection
{
    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web);

    private readonly SemaphoreSlim _sendLock = new(1, 1);

    private static readonly Encoding TextEncoding = new UTF8Encoding(false, true);

    public WebSocket Socket { get; }

    public WebSocketConnection(WebSocket socket)
    {
        Socket = socket;
    }

    /// <summary>
    /// 发送消息
    /// </summary>
    /// <param name="message">消息</param>
    /// <param name="cancellationToken"></param>
    /// <typeparam name="T">消息类型</typeparam>
    /// <summary>
    /// 序列化并发送一条消息。
    /// </summary>
    public async Task SendAsync<T>(
        WebSocketMessage<T> message,
        CancellationToken cancellationToken)
    {
        var bytes = JsonSerializer.SerializeToUtf8Bytes(
            message, JsonOptions);

        //等待发送资格
        await _sendLock.WaitAsync(cancellationToken);

        try
        {
            await Socket.SendAsync(
                new ArraySegment<byte>(bytes),
                WebSocketMessageType.Text,
                true,
                cancellationToken);
        }
        finally
        {
            //发送完成或抛出异常，都要释放资格
            _sendLock.Release();
        }
    }

    /// <summary>
    /// 接收消息(将Json转换为C#对象)
    /// </summary>
    /// <param name="cancellationToken"></param>
    /// <typeparam name="T">消息类型</typeparam>
    /// <returns></returns>
    /// <exception cref="JsonException"></exception>
    /// <summary>
    /// 接收消息并按指定类型解析。
    /// </summary>
    public async Task<WebSocketMessage<T>?> ReceiveAsync<T>(
        CancellationToken cancellationToken)
    {
        while (true)
        {
            var json = await ReceiveTextAsync(cancellationToken);
            if (json == null)
                return null;

            try
            {
                return JsonSerializer.Deserialize<WebSocketMessage<T>>(json, JsonOptions)
                    ?? throw new JsonException("消息不能为 null");
            }
            catch (JsonException)
            {
                Console.WriteLine("消息的 JSON 格式不正确");
                // 跳过当前消息，继续等待下一条；取消和网络异常仍由调用方处理。
            }
        }
    }

    /// <summary>
    /// 接收字节、拼接完整消息、校验大小和 UTF-8
    /// </summary>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    /// <summary>
    /// 读取完整的 WebSocket 文本消息。
    /// </summary>
    private async Task<string?> ReceiveTextAsync(CancellationToken cancellationToken)
    {
        var buffer = new byte[4096];
        using var messageStream = new MemoryStream();

        while (true)
        {
            var result = await Socket.ReceiveAsync(
                new ArraySegment<byte>(buffer), cancellationToken);

            if (result.MessageType == WebSocketMessageType.Close)
            {
                await CloseOutputAsync(WebSocketCloseStatus.NormalClosure,
                    "连接关闭", cancellationToken);
                return null;
            }

            if (result.MessageType != WebSocketMessageType.Text)
            {
                await CloseOutputAsync(WebSocketCloseStatus.InvalidMessageType,
                    "只支持文本消息", cancellationToken);
                return null;
            }

            if (messageStream.Length + result.Count > 16 * 1024)
            {
                await CloseOutputAsync(WebSocketCloseStatus.MessageTooBig,
                    "消息过大", cancellationToken);
                return null;
            }

            messageStream.Write(buffer, 0, result.Count);
            if (!result.EndOfMessage)
                continue;

            try
            {
                return TextEncoding.GetString(messageStream.ToArray());
            }
            catch (DecoderFallbackException)
            {
                await CloseOutputAsync(WebSocketCloseStatus.InvalidPayloadData,
                    "文本必须是有效的 UTF-8", cancellationToken);
                return null;
            }
        }
    }

    /// <summary>
    /// 关闭 WebSocket 输出连接。
    /// </summary>
    private async Task CloseOutputAsync(
        WebSocketCloseStatus status,
        string description,
        CancellationToken cancellationToken)
    {
        // 关闭帧与普通消息共用发送锁。
        await _sendLock.WaitAsync(cancellationToken);
        try
        {
            if (Socket.State is WebSocketState.Open or WebSocketState.CloseReceived)
                await Socket.CloseOutputAsync(status, description, cancellationToken);
        }
        finally
        {
            _sendLock.Release();
        }
    }
}

namespace game_vs_backend.Common.Contracts;

public class WebSocketMessage<T>
{
    public string Type { get; set; } = "";

    public string RequestId { get; set; } = "";

    public T? Payload { get; set; }
}
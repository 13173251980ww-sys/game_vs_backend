namespace game_vs_backend.Features.Rooms;

public class RoomChatMessage
{
    public long Id { get; set; }

    public int RoomId { get; set; }

    public int SenderId { get; set; }

    public string SenderUsername { get; set; } = "";

    public string Content { get; set; } = "";

    public DateTime SentAtUtc { get; set; }
}
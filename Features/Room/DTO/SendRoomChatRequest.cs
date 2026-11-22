namespace game_vs_backend.Features.Rooms.DTO;

public class SendRoomChatRequest
{
    public int RoomId { get; set; }

    public string Content { get; set; } = "";
}
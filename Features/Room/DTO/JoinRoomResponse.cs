namespace game_vs_backend.Features.Rooms;

public class JoinRoomResponse
{
    public int RoomId { get; set; }
    public string RoomName { get; set; } = "";
    public int OwnerId { get; set; }
    public int PlayerCount { get; set; }
    public int MaxPlayers { get; set; }
    public RoomMember[] Members { get; set; } = Array.Empty<RoomMember>();
}
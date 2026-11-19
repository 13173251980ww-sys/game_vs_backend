namespace game_vs_backend.Features.Rooms;

public class CreateRoomResponse
{
    public int RoomId { get; set; }
    public string RoomName { get; set; } = "";
    public int PlayerCount { get; set; }
    public int MaxPlayers { get; set; }
}
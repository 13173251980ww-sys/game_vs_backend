namespace game_vs_backend.Features.Rooms;

public class Room
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public int OwnerId { get; set; }
    
    public List<RoomMember> Members { get; set; } = new();
    
    public int MaxPlayers { get; set; } = 2;
}
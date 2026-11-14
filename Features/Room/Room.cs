namespace game_vs_backend.Features.Rooms;

public class Room
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public int OwnerId { get; set; }
}
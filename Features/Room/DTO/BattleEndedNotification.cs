namespace game_vs_backend.Features.Rooms;

public class BattleEndedNotification
{
    public int RoomId { get; set; }
    public Guid BattleId { get; set; }
}

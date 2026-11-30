using game_vs_backend.Features.Rooms;

namespace game_vs_backend.Features.Room;

public class BattleSettlement
{
    public Guid BattleId { get; set; }
    public BattleOutcome Outcome { get; set; }
}

using game_vs_backend.Common.Interfaces;
using game_vs_backend.Features.Battle;

namespace game_vs_backend.Features.Rooms;

public class Room : IUpdatedAt
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public int OwnerId { get; set; }
    
    public List<RoomMember> Members { get; set; } = new();
    
    public int MaxPlayers { get; set; } = 2;

    public Guid? BattleId { get; set; }
    public BattleOutcome? BattleOutcome { get; set; }

    public DateTime UpdatedAtUtc { get; set; }
}

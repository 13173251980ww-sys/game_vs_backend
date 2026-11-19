using game_vs_backend.Common.Interfaces;

namespace game_vs_backend.Features.Character;

public class PlayerCharacter : IUpdatedAt
{
    public int AccountId { get; set; }
    public int CharacterId { get; set; }
    public DateTime AcquiredAtUtc { get; set; }
    
    public int Quantity { get; set; } = 1;

    public DateTime UpdatedAtUtc { get; set; }
}

namespace game_vs_backend.Features.Gacha;

public class GachaOptions
{
    public int DrawCost { get; set; }
    public int[] CharacterIds { get; set; } = [];
    
    public int FallbackCharacterId { get; set; }
}
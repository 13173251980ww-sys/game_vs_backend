using game_vs_backend.Common.Interfaces;

namespace game_vs_backend.Features.Auth;

public class Account : IUpdatedAt
{
    public int Id { get; set; }
    public string Username { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public int Coins { get; set; } = 0;
    public int WinCount { get; set; }
    public int LossCount { get; set; }

    public DateTime UpdatedAtUtc { get; set; }
}

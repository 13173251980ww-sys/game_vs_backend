namespace game_vs_backend.Features.Auth;

public class Account
{
    public int Id { get; set; }
    public string Username { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public int Coins { get; set; } = 0;
}
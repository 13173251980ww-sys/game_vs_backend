namespace game_vs_backend.Features.Auth;

public class RegisterResponse
{
    public int Id { get; set; }
    public string Username { get; set; } = "";
    public string AccessToken { get; set; } = "";
}

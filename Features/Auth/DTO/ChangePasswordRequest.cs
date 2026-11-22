namespace game_vs_backend.Features.Auth;

public class ChangePasswordRequest
{
    public string OldPassword { get; set; } = "";

    public string NewPassword { get; set; } = "";
}

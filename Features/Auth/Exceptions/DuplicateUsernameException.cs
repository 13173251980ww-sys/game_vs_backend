namespace game_vs_backend.Features.Auth;

public class DuplicateUsernameException : Exception
{
    public DuplicateUsernameException(Exception innerException) : base("用户名已存在", innerException) { }
}

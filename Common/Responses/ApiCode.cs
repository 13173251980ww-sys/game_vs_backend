namespace game_vs_backend.Common.Responses;

public enum ApiCode
{
    Ok,
    InvalidUsername,
    InvalidPassword,
    UsernameAlreadyExists,
    InternalError,
    InvalidCredentials,
    Unauthorized
}
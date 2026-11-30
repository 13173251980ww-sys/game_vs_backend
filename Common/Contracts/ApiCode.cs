namespace game_vs_backend.Common.Contracts;

public enum ApiCode
{
    InvalidUsername,
    InvalidPassword,
    UsernameAlreadyExists,
    InternalError,
    InvalidCredentials,
    Unauthorized,
    RoomNotFound,
    RoomFull,
    GachaPoolExhausted,
    InsufficientCoins,
    CannotAddSelf,
    FriendTargetNotFound,
    AlreadyFriends,
    FriendRequestAlreadyPending,
    FriendRequestNotPending,
    FriendRequestAlreadyReceived,
    RoomNotMember,
    IncorrectOldPassword,
    PasswordUnchanged,
    PasswordChangeConflict,
    CharacterNotOwned,
    CharacterCannotBattle,
    RoomNotOwner,
    RoomNotFull,
    RoomCharactersNotSelected,
    RoomBattleAlreadyStarted,
    RoomBattleMismatch,
    InvalidBattleOutcome
}

namespace game_vs_backend.Common.Contracts;

public class ApiResponse<T> where T : class
{
    public string Code { get; set; }
    public T? Data { get; set; }
    public string Msg { get; set; }
    
    public static ApiResponse<T> Fail(ApiCode code)
    {
        var (responseCode, message) = code switch
        {
            ApiCode.IncorrectOldPassword => ("10006", "旧密码不正确"),
            ApiCode.PasswordUnchanged => ("10007", "新密码不能与旧密码相同"),
            ApiCode.PasswordChangeConflict => ("10008", "密码已发生变化，请使用当前密码重试"),
            ApiCode.InvalidUsername => ("10001", "用户名字符长度必须在 1 到 8 之间"),
            ApiCode.InvalidPassword => ("10002", "密码字符长度必须在 15 到 20 之间"),
            ApiCode.UsernameAlreadyExists => ("10003", "用户名已存在"),
            ApiCode.InvalidCredentials => ("10004", "用户名或密码错误"),
            ApiCode.Unauthorized => ("10005", "登录状态无效，请重新登录"),
            ApiCode.RoomNotFound => ("20001", "房间不存在"),
            ApiCode.RoomFull => ("20002", "房间已满"),
            ApiCode.RoomNotMember => ("20003", "你不是该房间的成员"),
            ApiCode.CharacterNotOwned => ("20004", "你尚未拥有该角色"),
            ApiCode.CharacterCannotBattle => ("20005", "该角色无法出战"),
            ApiCode.RoomNotOwner => ("20006", "只有房主可以开始战斗"),
            ApiCode.RoomNotFull => ("20007", "房间未满，无法开始战斗"),
            ApiCode.RoomCharactersNotSelected => ("20008", "请等待两名玩家都选好角色"),
            ApiCode.RoomBattleAlreadyStarted => ("20009", "该房间已开始战斗"),
            ApiCode.RoomBattleMismatch => ("20010", "对局编号与当前战斗不匹配"),
            ApiCode.InvalidBattleOutcome => ("20011", "战斗结算结果不正确"),
            ApiCode.GachaPoolExhausted => ("30001", "卡池角色已集齐"),
            ApiCode.InsufficientCoins => ("30002","金币不足，无法进行抽卡"),
            ApiCode.CannotAddSelf => ("40001","不能添加自己为好友"),
            ApiCode.FriendTargetNotFound =>("40002","找不到目标好友"),
            ApiCode.AlreadyFriends=>("40003","已经与该玩家是好友了"),
            ApiCode.FriendRequestAlreadyPending =>("40004","好友请求已发送，请等待对方回应"),
            ApiCode.FriendRequestNotPending =>("40005","好友申请不在待处理状态"),
            ApiCode.FriendRequestAlreadyReceived =>("40006","对方已向你发送好友申请，请前往好友申请列表处理"),
            ApiCode.InternalError => ("90000", "服务器暂时无法处理请求")
        };

        return new ApiResponse<T>
        {
            Code = responseCode,
            Msg = message,
            Data = null
        };
    }

    public static ApiResponse<T> Success(T data)
    {
        return new ApiResponse<T>
        {
            Code = "00000",
            Data = data,
            Msg = "",
        };
    }
}

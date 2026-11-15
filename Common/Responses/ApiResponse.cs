namespace game_vs_backend.Common.Responses;

public class ApiResponse<T> where T : class
{
    public string Code { get; set; }
    public T? Data { get; set; }
    public string Msg { get; set; }
    
    public static ApiResponse<T> Fail(ApiCode code)
    {
        var (responseCode, message) = code switch
        {
            ApiCode.InvalidUsername => ("10001", "用户名字符长度必须在 1 到 8 之间"),
            ApiCode.InvalidPassword => ("10002", "密码字符长度必须在 15 到 20 之间"),
            ApiCode.UsernameAlreadyExists => ("10003", "用户名已存在"),
            ApiCode.InvalidCredentials => ("10004", "用户名或密码错误"),
            ApiCode.Unauthorized => ("10005", "登录状态无效，请重新登录"),
            ApiCode.RoomNotFound => ("20001", "房间不存在"),
            ApiCode.RoomFull => ("20002", "房间已满"),
            ApiCode.GachaPoolExhausted => ("30001", "卡池角色已集齐"),
            ApiCode.InsufficientCoins => ("30002","金币不足，无法进行抽卡"),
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
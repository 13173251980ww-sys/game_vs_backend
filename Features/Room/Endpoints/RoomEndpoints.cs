using game_vs_backend.Common.Authentication;
using game_vs_backend.Features.Rooms;

namespace game_vs_backend.Features.Room;

/// <summary>
/// 注册房间管理、选角和聊天历史接口。
/// </summary>
public static class RoomEndpoints
{
    /// <summary>
    /// 注册房间相关 HTTP 路由。
    /// </summary>
    public static void MapRoomEndpoints(this WebApplication app)
    {
        app.MapPost("/api/rooms", CreateRoom)
            .RequireAuthorization();

        app.MapGet("/api/rooms", GetRooms)
            .RequireAuthorization();

        app.MapGet("/api/rooms/{roomId:int}", GetRoomDetail)
            .RequireAuthorization();

        app.MapPut("/api/rooms/{roomId:int}/character", SelectCharacter)
            .RequireAuthorization();

        app.MapGet("/api/rooms/{roomId:int}/messages", GetChatHistory)
            .RequireAuthorization();

        app.MapPost("/api/rooms/{roomId:int}/join", JoinRoom)
            .RequireAuthorization();

        app.MapPost("/api/rooms/{roomId:int}/leave", LeaveRoom)
            .RequireAuthorization();
    }

    /// <summary>
    /// 为当前用户创建房间。
    /// </summary>
    private static async Task<IResult> CreateRoom(
        CreateRoomRequest? request,
        CurrentUser currentUser,
        RoomService roomService)
    {
        var response = await roomService.CreateRoomAsync(request, currentUser.AccountId);

        return response.Code == "00000"
            ? Results.Json(response, statusCode: StatusCodes.Status201Created)
            : Results.Ok(response);
    }

    /// <summary>
    /// 获取房间列表。
    /// </summary>
    private static async Task<IResult> GetRooms(
        RoomService roomService)
    {
        var response = await roomService.GetRoomsAsync();

        return Results.Ok(response);
    }

    /// <summary>
    /// 获取当前用户所在房间的详情。
    /// </summary>
    private static async Task<IResult> GetRoomDetail(
        int roomId,
        CurrentUser currentUser,
        RoomService roomService)
    {
        var response = await roomService.GetRoomDetailAsync(roomId, currentUser.AccountId);

        return Results.Ok(response);
    }

    /// <summary>
    /// 更新当前房间成员选择的角色。
    /// </summary>
    private static async Task<IResult> SelectCharacter(
        int roomId,
        SelectRoomCharacterRequest request,
        CurrentUser currentUser,
        RoomService roomService,
        CancellationToken cancellationToken)
    {
        var response = await roomService.SelectCharacterAsync(
            roomId, currentUser.AccountId, request.CharacterId, cancellationToken);

        return Results.Ok(response);
    }

    /// <summary>
    /// 获取房间聊天历史。
    /// </summary>
    private static async Task<IResult> GetChatHistory(
        int roomId,
        CurrentUser currentUser,
        RoomService roomService,
        CancellationToken cancellationToken)
    {
        var response = await roomService.GetChatHistoryAsync(
            roomId, currentUser.AccountId, cancellationToken);

        return Results.Ok(response);
    }

    /// <summary>
    /// 请求将当前用户加入指定房间。
    /// </summary>
    private static async Task<IResult> JoinRoom(
        int roomId,
        CurrentUser currentUser,
        RoomService roomService)
    {
        var response = await roomService.JoinRoomAsync(roomId, currentUser.AccountId);

        return Results.Ok(response);
    }

    /// <summary>
    /// 请求当前用户离开指定房间。
    /// </summary>
    private static async Task<IResult> LeaveRoom(
        int roomId,
        CurrentUser currentUser,
        RoomService roomService)
    {
        var response = await roomService.LeaveRoomAsync(roomId, currentUser.AccountId);

        return Results.Ok(response);
    }
}

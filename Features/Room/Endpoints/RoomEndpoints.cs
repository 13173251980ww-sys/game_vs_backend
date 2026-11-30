using game_vs_backend.Common.Authentication;
using game_vs_backend.Features.Rooms;

namespace game_vs_backend.Features.Room;

public static class RoomEndpoints
{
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

        app.MapPost("/api/rooms/{roomId:int}/battle/start", StartBattle)
            .RequireAuthorization();

        app.MapPost("/api/rooms/{roomId:int}/battle/settle", SettleBattle)
            .RequireAuthorization();

        app.MapPost("/api/rooms/{roomId:int}/battle/end", EndBattle)
            .RequireAuthorization();

        app.MapGet("/api/rooms/{roomId:int}/messages", GetChatHistory)
            .RequireAuthorization();

        app.MapPost("/api/rooms/{roomId:int}/join", JoinRoom)
            .RequireAuthorization();

        app.MapPost("/api/rooms/{roomId:int}/leave", LeaveRoom)
            .RequireAuthorization();
    }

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

    private static async Task<IResult> GetRooms(
        RoomService roomService)
    {
        var response = await roomService.GetRoomsAsync();

        return Results.Ok(response);
    }

    private static async Task<IResult> GetRoomDetail(
        int roomId,
        CurrentUser currentUser,
        RoomService roomService)
    {
        var response = await roomService.GetRoomDetailAsync(roomId, currentUser.AccountId);

        return Results.Ok(response);
    }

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

    private static async Task<IResult> StartBattle(
        int roomId,
        CurrentUser currentUser,
        RoomService roomService,
        CancellationToken cancellationToken)
    {
        var response = await roomService.StartBattleAsync(
            roomId, currentUser.AccountId, cancellationToken);

        return Results.Ok(response);
    }

    private static async Task<IResult> SettleBattle(
        int roomId,
        BattleSettlement request,
        CurrentUser currentUser,
        RoomService roomService,
        CancellationToken cancellationToken)
    {
        var response = await roomService.SettleBattleAsync(
            roomId, request, currentUser.AccountId, cancellationToken);
        return Results.Ok(response);
    }

    private static async Task<IResult> EndBattle(
        int roomId,
        EndBattleRequest request,
        CurrentUser currentUser,
        RoomService roomService,
        CancellationToken cancellationToken)
    {
        var response = await roomService.EndBattleAsync(
            roomId, request.BattleId, currentUser.AccountId, cancellationToken);
        return Results.Ok(response);
    }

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

    private static async Task<IResult> JoinRoom(
        int roomId,
        CurrentUser currentUser,
        RoomService roomService)
    {
        var response = await roomService.JoinRoomAsync(roomId, currentUser.AccountId);

        return Results.Ok(response);
    }

    private static async Task<IResult> LeaveRoom(
        int roomId,
        CurrentUser currentUser,
        RoomService roomService)
    {
        var response = await roomService.LeaveRoomAsync(roomId, currentUser.AccountId);

        return Results.Ok(response);
    }
}

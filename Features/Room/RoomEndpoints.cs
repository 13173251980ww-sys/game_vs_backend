using System.Collections.Concurrent;
using System.Security.Claims;
using game_vs_backend.Common.Responses;
using Microsoft.EntityFrameworkCore;

namespace game_vs_backend.Features.Rooms;

public static class RoomEndpoints
{
    private static readonly ConcurrentDictionary<int, Room> Rooms = new();
    private static int _nextRoomId;

    public static void MapRoomEndpoints(this WebApplication app)
    {
        app.MapPost("/api/rooms", CreateRoom)
            .RequireAuthorization();
        
        app.MapGet("/api/rooms", GetRooms)
            .RequireAuthorization();
    }

    private static async Task<IResult> CreateRoom(
        CreateRoomRequest? request,
        ClaimsPrincipal user,
        GameDbContext db)
    {
        //从当前用户的JWT声明sub中读取账号ID作为房主ID。并检查ID是否缺失
        if (!int.TryParse(user.FindFirst("sub")?.Value, out var ownerId))
        {
            return Results.Ok(ApiResponse<CreateRoomResponse>.Fail(ApiCode.Unauthorized));
        }
        
        //根据账号ID查询数据库中的账号
        var account = await db.Accounts
            .AsNoTracking()
            .SingleOrDefaultAsync(a => a.Id == ownerId);
        
        //检查账号是否存在
        if (account is null)
        {
            return Results.Ok(ApiResponse<CreateRoomResponse>.Fail(ApiCode.Unauthorized));
        }
        
        //读取请求中的房间名
        var roomName = request?.RoomName?.Trim();

        //如果没有设置房间名，就用玩家的名字做房间名
        if (string.IsNullOrEmpty(roomName))
        {
            roomName = $"{account.Username}的房间";
        }
        
        //创建房间
        var room = new Room
        {
            Id = Interlocked.Increment(ref _nextRoomId),
            Name = roomName,
            OwnerId = ownerId
        };

        Rooms[room.Id] = room;
        
        //返回响应体。房间ID,房间名字，当前玩家数量，最大玩家数量
        var response = new CreateRoomResponse
        {
            RoomId = room.Id,
            RoomName = room.Name,
            PlayerCount = 1,
            MaxPlayers = 2
        };
        
        return Results.Json(
            ApiResponse<CreateRoomResponse>.Success(response),
            statusCode: StatusCodes.Status201Created);
    }
    
    private static IResult GetRooms()
    {
        var rooms = Rooms.Values
            .OrderBy(room => room.Id)
            .Select(room => new CreateRoomResponse
            {
                RoomId = room.Id,
                RoomName = room.Name,
                PlayerCount = 1,
                MaxPlayers = 2
            })
            .ToArray();

        var response = new RoomListResponse
        {
            Rooms = rooms
        };

        return Results.Ok(ApiResponse<RoomListResponse>.Success(response));
    }
}
using System.Data;
using System.Security.Claims;
using game_vs_backend.Common.Responses;
using game_vs_backend.Features.Rooms;
using Microsoft.EntityFrameworkCore;

namespace game_vs_backend.Features.Room;

public static class RoomEndpoints
{
    public static void MapRoomEndpoints(this WebApplication app)
    {
        app.MapPost("/api/rooms", CreateRoom)
            .RequireAuthorization();
        
        app.MapGet("/api/rooms", GetRooms)
            .RequireAuthorization();
        
        app.MapPost("/api/rooms/{roomId:int}/join", JoinRoom)
            .RequireAuthorization();
        
        app.MapPost("/api/rooms/{roomId:int}/leave", LeaveRoom)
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

        //如果没有设置房间名，则使用默认房间名
        if (string.IsNullOrEmpty(roomName))
        {
            var suffix = Guid.NewGuid().ToString("N")[..4].ToUpperInvariant();
            roomName = $"对战房间-{suffix}";
        }
        
        // 创建房间，Id 由数据库自动生成。
        var room = new Rooms.Room
        {
            Name = roomName,
            OwnerId = ownerId
        };
        
        // 把房主加入成员列表。
        room.Members.Add(new RoomMember
        {
            AccountId = account.Id,
            Username = account.Username
        });
        
        
        db.Rooms.Add(room);
        
        //数据库保存
        await db.SaveChangesAsync();
        
        //返回响应体。房间ID,房间名字，当前玩家数量，最大玩家数量
        var response = new CreateRoomResponse
        {
            RoomId = room.Id,
            RoomName = room.Name,
            PlayerCount = room.Members.Count,
            MaxPlayers = room.MaxPlayers
        };
        
        return Results.Json(
            ApiResponse<CreateRoomResponse>.Success(response),
            statusCode: StatusCodes.Status201Created);
    }
    
    private static async Task<IResult> GetRooms(GameDbContext db)
    {
        // 查询房间，按房间 ID 排序，并生成返回给客户端的数据。
        var rooms = await db.Rooms
            .AsNoTracking()
            .OrderBy(room => room.Id)
            .Select(room => new CreateRoomResponse
            {
                RoomId = room.Id,
                RoomName = room.Name,
                PlayerCount = room.Members.Count,
                MaxPlayers = room.MaxPlayers
            })
            .ToArrayAsync();

        var response = new RoomListResponse
        {
            Rooms = rooms
        };

        return Results.Ok(ApiResponse<RoomListResponse>.Success(response));
    }
    
    private static async Task<IResult> JoinRoom(
        int roomId,
        ClaimsPrincipal user,
        GameDbContext db) {
        // 从 JWT 读取当前申请加入的玩家账号 ID
        if (!int.TryParse(user.FindFirst("sub")?.Value, out var accountId))
        {
            return Results.Ok(
                ApiResponse<JoinRoomResponse>.Fail(ApiCode.Unauthorized));
        }

        // 检验账号是否存在
        var account = await db.Accounts
            .AsNoTracking()
            .SingleOrDefaultAsync(a => a.Id == accountId);

        if (account is null)
        {
            return Results.Ok(
                ApiResponse<JoinRoomResponse>.Fail(ApiCode.Unauthorized));
        }

        //开启事务
        await using var transaction = await db.Database
            .BeginTransactionAsync(IsolationLevel.ReadCommitted);

        //查询房间
        var rooms = await db.Rooms
            .FromSqlInterpolated(
                $"SELECT * FROM `rooms` WHERE `Id` = {roomId} FOR UPDATE")
            .ToListAsync();

        var room = rooms.SingleOrDefault();

        if (room is null)
        {
            return Results.Ok(
                ApiResponse<JoinRoomResponse>.Fail(ApiCode.RoomNotFound));
        }

        //从数据库加载成员列表到房间
        await db.Entry(room)
            .Collection(r => r.Members)
            .LoadAsync();

        //检查当前玩家是否已加入
        bool alreadyJoined = room.Members
            .Any(member => member.AccountId == accountId);

        if (!alreadyJoined)
        {
            //检查房间是否已满
            if (room.Members.Count >= room.MaxPlayers)
            {
                return Results.Ok(
                    ApiResponse<JoinRoomResponse>.Fail(ApiCode.RoomFull));
            }

            //将当前玩家加入房间成员列表
            room.Members.Add(new RoomMember
            {
                RoomId = room.Id,
                AccountId = account.Id,
                Username = account.Username
            });
            
            //保存数据库
            await db.SaveChangesAsync();
        }
        
        var response = new JoinRoomResponse
        {
            RoomId = room.Id,
            RoomName = room.Name,
            OwnerId = room.OwnerId,
            PlayerCount = room.Members.Count,
            MaxPlayers = room.MaxPlayers,
            Members = room.Members.ToArray()
        };

        //结束事务
        await transaction.CommitAsync();

        return Results.Ok(
            ApiResponse<JoinRoomResponse>.Success(response));
    }
    
    private static async Task<IResult> LeaveRoom(
        int roomId,
        ClaimsPrincipal user,
        GameDbContext db)
    {
        //从JWT令牌中获取玩家ID
        if (!int.TryParse(user.FindFirst("sub")?.Value, out var accountId))
        {
            return Results.Ok(
                ApiResponse<LeaveRoomResponse>.Fail(ApiCode.Unauthorized));
        }
        //开启事务
        await using var transaction = await db.Database
            .BeginTransactionAsync(IsolationLevel.ReadCommitted);

        //找到当前要退出的房间
        var rooms = await db.Rooms
            .FromSqlInterpolated(
                $"SELECT * FROM `rooms` WHERE `Id` = {roomId} FOR UPDATE")
            .ToListAsync();

        var room = rooms.SingleOrDefault();

        if (room is null)
        {
            return Results.Ok(
                ApiResponse<LeaveRoomResponse>.Fail(ApiCode.RoomNotFound));
        }

        //找到当前要退出的玩家
        var member = await db.RoomMembers.SingleOrDefaultAsync(
            m => m.RoomId == roomId && m.AccountId == accountId);

        if (member is null)
        {
            await transaction.CommitAsync();

            return Results.Ok(
                ApiResponse<LeaveRoomResponse>.Success(new LeaveRoomResponse
                {
                    RoomId = roomId,
                    RoomDeleted = false
                }));
        }
        
        db.RoomMembers.Remove(member);
        
        bool roomDeleted = false;
        
        if (room.OwnerId == accountId)
        {
            //房主退出时，从其余成员中选出账号 ID 最小的玩家接任
            var nextOwner = await db.RoomMembers
                .Where(m => m.RoomId == roomId && m.AccountId != accountId)
                .OrderBy(m => m.AccountId)
                .FirstOrDefaultAsync();

            //没有其他成员,就解散房间
            if (nextOwner is null)
            {
                db.Rooms.Remove(room);
                roomDeleted = true;
            }
            else
            {
                room.OwnerId = nextOwner.AccountId;
            }
        }

        
        await db.SaveChangesAsync();
        //提交事务
        await transaction.CommitAsync();

        return Results.Ok(
            ApiResponse<LeaveRoomResponse>.Success(new LeaveRoomResponse
            {
                RoomId = roomId,
                RoomDeleted = roomDeleted
            }));
    }
}
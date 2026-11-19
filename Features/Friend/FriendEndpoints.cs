using System.Security.Claims;
using game_vs_backend.Common.Responses;
using Microsoft.EntityFrameworkCore;

namespace game_vs_backend.Features.Friend;

public static class FriendEndpoints
{
    public static void MapFriendpoints(this WebApplication app)
    {
        app.MapGet("/api/friends/search",SearchPlayers).RequireAuthorization();
        
        app.MapPost("/api/friends/requests", SendRequest).RequireAuthorization();
        
        app.MapGet("/api/friends/requests", GetRequests).RequireAuthorization();
        
        app.MapPost("/api/friends/requests/{requestId:int}/accept", AcceptRequest).RequireAuthorization();
        
        app.MapPost("/api/friends/requests/{requestId:int}/reject", RejectRequest).RequireAuthorization();
        
        app.MapGet("/api/friends", GetFriends).RequireAuthorization();
    }

    private static async Task<IResult> SearchPlayers(string? keyword,ClaimsPrincipal user,GameDbContext db)
    {
        //从JWT令牌中获取用户ID
        if (!int.TryParse(user.FindFirst("sub")?.Value, out var accountId))
            return Results.Ok(ApiResponse<FriendSearchResponse>.Fail(ApiCode.Unauthorized));

        //模糊搜索
        var searchText = keyword?.Trim();
        if (string.IsNullOrEmpty(searchText))
            return Results.Ok(ApiResponse<FriendSearchResponse>.Success(new FriendSearchResponse()));

        var players = await db.Accounts
            .Where(account => account.Id != accountId &&
                              account.Username.Contains(searchText))
            .OrderBy(account => account.Username)
            .ThenBy(account => account.Id)
            .Take(20)
            .Select(account => new FriendSearchItem
            {
                AccountId = account.Id,
                Username = account.Username
            })
            .ToArrayAsync();
        
        return Results.Ok(ApiResponse<FriendSearchResponse>.Success(new FriendSearchResponse { Players = players }));
    }

    private static async Task<IResult> SendRequest(
        SendFriendRequest request,
        ClaimsPrincipal user,
        GameDbContext db)
    {
        //从JWT令牌中获取用户ID
        if (!int.TryParse(user.FindFirst("sub")?.Value, out var senderId))
        {
            return Results.Ok(ApiResponse<SendFriendResponse>.Fail(ApiCode.Unauthorized));
        }

        int receiverId = request.ReceiverId;
        //检验发送者和接收者是否是同一个人
        if (receiverId == senderId)
        {
            return Results.Ok(ApiResponse<SendFriendResponse>.Fail(ApiCode.CannotAddSelf));
        }

        //检验接收好友申请的账号是否存在
        bool receiverExists = receiverId > 0 && await db.Accounts.AnyAsync(account => account.Id == receiverId);

        if (!receiverExists)
        {
            return Results.Ok(ApiResponse<SendFriendResponse>.Fail(ApiCode.FriendTargetNotFound));
        }
        
        var existingRequests = await db.FriendRequests
            .Where(item =>
                (item.SenderId == senderId && item.ReceiverId == receiverId) ||
                (item.SenderId == receiverId && item.ReceiverId == senderId))
            .Select(item => new
            {
                item.SenderId,
                item.ReceiverId,
                item.Status
            })
            .ToListAsync();
        
        if (existingRequests.Any(item =>
                item.Status == FriendRequestStatus.Accepted))
        {
            return Results.Ok(
                ApiResponse<SendFriendResponse>.Fail(ApiCode.AlreadyFriends));
        }

        //当前玩家已经向对方发送申请
        if (existingRequests.Any(item =>
                item.SenderId == senderId &&
                item.Status == FriendRequestStatus.Pending))
        {
            return Results.Ok(
                ApiResponse<SendFriendResponse>.Fail(
                    ApiCode.FriendRequestAlreadyPending));
        }

        //对方已经向当前玩家发送申请
        if (existingRequests.Any(item =>
                item.SenderId == receiverId &&
                item.Status == FriendRequestStatus.Pending))
        {
            return Results.Ok(
                ApiResponse<SendFriendResponse>.Fail(
                    ApiCode.FriendRequestAlreadyReceived));
        }
        
        //将好友申请记录存入数据库中
        var friendRequest = new FriendRequest
        {
            SenderId = senderId,
            ReceiverId = receiverId,
            Status = FriendRequestStatus.Pending
        };
        
        db.FriendRequests.Add(friendRequest);
        await db.SaveChangesAsync();
        
        var response = new SendFriendResponse
        {
            RequestId = friendRequest.Id,
            SenderId = senderId,
            ReceiverId = receiverId
        };

        return Results.Ok(ApiResponse<SendFriendResponse>.Success(response));
    }
    
    private static async Task<IResult> GetRequests(
        ClaimsPrincipal user,
        GameDbContext db)
    {
        if (!int.TryParse(user.FindFirst("sub")?.Value, out var accountId))
        {
            return Results.Ok(
                ApiResponse<GetFriendResponse>.Fail(ApiCode.Unauthorized));
        }

        var requests = await (
                from request in db.FriendRequests
                join sender in db.Accounts on request.SenderId equals sender.Id
                where request.ReceiverId == accountId &&
                      request.Status == FriendRequestStatus.Pending
                orderby request.CreatedAtUtc descending, request.Id descending
                select new FriendRequestItem
                {
                    RequestId = request.Id,
                    SenderId = request.SenderId,
                    SenderUsername = sender.Username,
                    CreatedAtUtc = request.CreatedAtUtc
                })
            .ToArrayAsync();

        var response = new GetFriendResponse
        {
            Requests = requests
        };

        return Results.Ok(ApiResponse<GetFriendResponse>.Success(response));
    }
    
    private static async Task<IResult> AcceptRequest(
        int requestId,
        ClaimsPrincipal user,
        GameDbContext db)
    {
        if (!int.TryParse(user.FindFirst("sub")?.Value, out var accountId))
        {
            return Results.Ok(
                ApiResponse<AcceptFriendResponse>.Fail(ApiCode.Unauthorized));
        }

        //更新好友申请状态为已接受
        int updatedRows = await db.FriendRequests
            .Where(request => request.Id == requestId &&
                              request.ReceiverId == accountId &&
                              request.Status == FriendRequestStatus.Pending)
            .ExecuteUpdateAsync(setters => setters.SetProperty(
                request => request.Status,
                FriendRequestStatus.Accepted));

        if (updatedRows == 0)
        {
            return Results.Ok(ApiResponse<AcceptFriendResponse>.Fail(ApiCode.FriendRequestNotPending));
        }

        return Results.Ok(ApiResponse<AcceptFriendResponse>.Success(new AcceptFriendResponse { RequestId = requestId }));
    }
    
    private static async Task<IResult> RejectRequest(
        int requestId,
        ClaimsPrincipal user,
        GameDbContext db)
    {
        //从JWT令牌中获取账号ID
        if (!int.TryParse(user.FindFirst("sub")?.Value, out var accountId))
        {
            return Results.Ok(ApiResponse<RejectFriendResponse>.Fail(ApiCode.Unauthorized));
        }
        
        int updatedRows = await db.FriendRequests
            .Where(request => request.Id == requestId &&
                              request.ReceiverId == accountId &&
                              request.Status == FriendRequestStatus.Pending)
            .ExecuteUpdateAsync(setters => setters.SetProperty(
                request => request.Status,
                FriendRequestStatus.Rejected));

        if (updatedRows == 0)
        {
            return Results.Ok(ApiResponse<RejectFriendResponse>.Fail(ApiCode.FriendRequestNotPending));
        }
        
        return Results.Ok(ApiResponse<RejectFriendResponse>.Success(new RejectFriendResponse { RequestId = requestId }));
    }
    
    private static async Task<IResult> GetFriends(
        ClaimsPrincipal user,
        GameDbContext db)
    {
        if (!int.TryParse(user.FindFirst("sub")?.Value, out var accountId))
        {
            return Results.Ok(
                ApiResponse<FriendListResponse>.Fail(ApiCode.Unauthorized));
        }
        
        //查询已接收的请求，取出对方的好友ID
        var friendIds = db.FriendRequests
            .Where(request =>
                request.Status == FriendRequestStatus.Accepted &&
                (request.SenderId == accountId ||
                 request.ReceiverId == accountId))
            .Select(request => request.SenderId == accountId
                ? request.ReceiverId
                : request.SenderId);
        
        //根据好友账号ID查询账号信息
        var friends = await db.Accounts
            .Where(account => friendIds.Contains(account.Id))
            .OrderBy(account => account.Username)
            .ThenBy(account => account.Id)
            .Select(account => new FriendListItem
            {
                AccountId = account.Id,
                Username = account.Username
            })
            .ToArrayAsync();
        
        return Results.Ok(
            ApiResponse<FriendListResponse>.Success(new FriendListResponse
            {
                Friends = friends
            }));
    }
}
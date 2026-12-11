using game_vs_backend.Common.Contracts;
using Microsoft.EntityFrameworkCore;

namespace game_vs_backend.Features.Friend.Services;
using Common.WebSockets;

/// <summary>
/// 处理玩家搜索、好友申请和好友关系查询。
/// </summary>
public class FriendService
{
    private readonly GameDbContext _db;
    private readonly WebSocketConnectionManager _connectionManager;

    public FriendService(
        GameDbContext db,
        WebSocketConnectionManager connectionManager)
    {
        _db = db;
        _connectionManager = connectionManager;
    }

    /// <summary>
    /// 按用户名关键字查询其他玩家。
    /// </summary>
    public async Task<ApiResponse<FriendSearchResponse>> SearchPlayersAsync(string? keyword, int accountId)
    {
        //模糊搜索
        var searchText = keyword?.Trim();
        if (string.IsNullOrEmpty(searchText))
            return ApiResponse<FriendSearchResponse>.Success(new FriendSearchResponse());

        var players = await _db.Accounts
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

        return ApiResponse<FriendSearchResponse>.Success(new FriendSearchResponse { Players = players });
    }

    /// <summary>
    /// 校验双方关系，保存好友申请并尝试推送通知。
    /// </summary>
    public async Task<ApiResponse<SendFriendResponse>> SendRequestAsync(SendFriendRequest request, int senderId)
    {
        int receiverId = request.ReceiverId;
        //检验发送者和接收者是否是同一个人
        if (receiverId == senderId)
        {
            return ApiResponse<SendFriendResponse>.Fail(ApiCode.CannotAddSelf);
        }

        //检验接收好友申请的账号是否存在
        bool receiverExists = receiverId > 0 && await _db.Accounts.AnyAsync(account => account.Id == receiverId);

        if (!receiverExists)
        {
            return ApiResponse<SendFriendResponse>.Fail(ApiCode.FriendTargetNotFound);
        }

        var existingRequests = await _db.FriendRequests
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
            return ApiResponse<SendFriendResponse>.Fail(ApiCode.AlreadyFriends);
        }

        //当前玩家已经向对方发送申请
        if (existingRequests.Any(item =>
                item.SenderId == senderId &&
                item.Status == FriendRequestStatus.Pending))
        {
            return ApiResponse<SendFriendResponse>.Fail(
                ApiCode.FriendRequestAlreadyPending);
        }

        //对方已经向当前玩家发送申请
        if (existingRequests.Any(item =>
                item.SenderId == receiverId &&
                item.Status == FriendRequestStatus.Pending))
        {
            return ApiResponse<SendFriendResponse>.Fail(
                ApiCode.FriendRequestAlreadyReceived);
        }

        //将好友申请记录存入数据库中
        var friendRequest = new FriendRequest
        {
            SenderId = senderId,
            ReceiverId = receiverId,
            Status = FriendRequestStatus.Pending
        };
        
        _db.FriendRequests.Add(friendRequest);
        await _db.SaveChangesAsync();
        
        //尝试通知被申请方,离线或发送失败不影响申请结果
        var senderUsername = await _db.Accounts
            .Where(account => account.Id == senderId)
            .Select(account => account.Username)
            .SingleAsync();
        
        var notification = new FriendRequestNotification
        {
            FriendRequestId = friendRequest.Id,
            SenderId = senderId,
            SenderUsername = senderUsername
        };
        
        var message = new WebSocketMessage<FriendRequestNotification>
        {
            Type = "friend.request.received",
            Payload = notification
        };
        
        // 申请已持久化；在线推送失败不影响已保存的申请。
        await _connectionManager.TrySendAsync(receiverId, message);

        var response = new SendFriendResponse
        {
            RequestId = friendRequest.Id,
            SenderId = senderId,
            ReceiverId = receiverId
        };

        return ApiResponse<SendFriendResponse>.Success(response);
    }

    /// <summary>
    /// 查询当前账号收到的待处理好友申请。
    /// </summary>
    public async Task<ApiResponse<GetFriendResponse>> GetRequestsAsync(int accountId)
    {
        var requests = await (
                from request in _db.FriendRequests
                join sender in _db.Accounts on request.SenderId equals sender.Id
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

        return ApiResponse<GetFriendResponse>.Success(response);
    }

    /// <summary>
    /// 确认接收方和待处理状态，接受申请并通知申请人。
    /// </summary>
    public async Task<ApiResponse<AcceptFriendResponse>> AcceptRequestAsync(int requestId, int accountId)
    {
        // 在更新前确认接收方，并查询推送需要的信息。
        var requestInfo = await (
                from request in _db.FriendRequests
                join receiver in _db.Accounts on request.ReceiverId equals receiver.Id
                where request.Id == requestId &&
                      request.ReceiverId == accountId &&
                      request.Status == FriendRequestStatus.Pending
                select new
                {
                    request.SenderId,
                    ReceiverUsername = receiver.Username
                })
            .SingleOrDefaultAsync();

        if (requestInfo == null)
        {
            return ApiResponse<AcceptFriendResponse>.Fail(ApiCode.FriendRequestNotPending);
        }

        var updatedAtUtc = DateTime.UtcNow;
        //更新好友申请状态为已接受
        int updatedRows = await _db.FriendRequests
            .Where(request => request.Id == requestId &&
                              request.ReceiverId == accountId &&
                              request.Status == FriendRequestStatus.Pending)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(request => request.Status, FriendRequestStatus.Accepted)
                .SetProperty(request => request.UpdatedAtUtc, updatedAtUtc));

        if (updatedRows == 0)
        {
            return ApiResponse<AcceptFriendResponse>.Fail(ApiCode.FriendRequestNotPending);
        }

        // 只有本次条件更新成功，才通知申请人；推送失败不改变同意结果。
        var message = new WebSocketMessage<FriendRequestAcceptedNotification>
        {
            Type = "friend.request.accepted",
            Payload = new FriendRequestAcceptedNotification
            {
                FriendRequestId = requestId,
                FriendId = accountId,
                FriendUsername = requestInfo.ReceiverUsername
            }
        };

        await _connectionManager.TrySendAsync(requestInfo.SenderId, message);

        return ApiResponse<AcceptFriendResponse>.Success(new AcceptFriendResponse { RequestId = requestId });
    }

    /// <summary>
    /// 确认接收方和待处理状态，将申请标记为已拒绝。
    /// </summary>
    public async Task<ApiResponse<RejectFriendResponse>> RejectRequestAsync(int requestId, int accountId)
    {
        var updatedAtUtc = DateTime.UtcNow;

        int updatedRows = await _db.FriendRequests
            .Where(request => request.Id == requestId &&
                              request.ReceiverId == accountId &&
                              request.Status == FriendRequestStatus.Pending)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(request => request.Status, FriendRequestStatus.Rejected)
                .SetProperty(request => request.UpdatedAtUtc, updatedAtUtc));

        if (updatedRows == 0)
        {
            return ApiResponse<RejectFriendResponse>.Fail(ApiCode.FriendRequestNotPending);
        }

        return ApiResponse<RejectFriendResponse>.Success(new RejectFriendResponse { RequestId = requestId });
    }

    /// <summary>
    /// 查询账号已建立的好友关系。
    /// </summary>
    public async Task<ApiResponse<FriendListResponse>> GetFriendsAsync(int accountId)
    {
        //查询已接收的请求，取出对方的好友ID
        var friendIds = _db.FriendRequests
            .Where(request =>
                request.Status == FriendRequestStatus.Accepted &&
                (request.SenderId == accountId ||
                 request.ReceiverId == accountId))
            .Select(request => request.SenderId == accountId
                ? request.ReceiverId
                : request.SenderId);

        //根据好友账号ID查询账号信息
        var friends = await _db.Accounts
            .Where(account => friendIds.Contains(account.Id))
            .OrderBy(account => account.Username)
            .ThenBy(account => account.Id)
            .Select(account => new FriendListItem
            {
                AccountId = account.Id,
                Username = account.Username,
                WinCount = account.WinCount,
                LossCount = account.LossCount
            })
            .ToArrayAsync();

        return ApiResponse<FriendListResponse>.Success(new FriendListResponse
        {
            Friends = friends
        });
    }
}

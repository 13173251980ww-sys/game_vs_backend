using System.Data;
using game_vs_backend.Common.Contracts;
using game_vs_backend.Common.WebSockets;
using game_vs_backend.Features.Character;
using Microsoft.Extensions.Options;
using game_vs_backend.Features.Rooms;
using Microsoft.EntityFrameworkCore;
using game_vs_backend.Features.Rooms.DTO;

namespace game_vs_backend.Features.Room;

public class RoomService
{
    private readonly GameDbContext _db;
    private readonly WebSocketConnectionManager _connectionManager;
    private readonly CharacterOptions _characterOptions;

    public RoomService(GameDbContext db, WebSocketConnectionManager connectionManager,
        IOptions<CharacterOptions> characterOptions)
    {
        _db = db;
        _connectionManager = connectionManager;
        _characterOptions = characterOptions.Value;
    }

    public async Task<ApiResponse<CreateRoomResponse>> CreateRoomAsync(CreateRoomRequest? request, int ownerId)
    {
        //根据账号ID查询数据库中的账号
        var account = await _db.Accounts
            .AsNoTracking()
            .SingleOrDefaultAsync(a => a.Id == ownerId);

        //检查账号是否存在
        if (account is null)
        {
            return ApiResponse<CreateRoomResponse>.Fail(ApiCode.Unauthorized);
        }

        //读取请求中的房间名
        var roomName = request?.RoomName?.Trim();

        //如果没有设置房间名，则使用默认房间名
        if (string.IsNullOrEmpty(roomName))
        {
            var suffix = Guid.NewGuid().ToString("N")[..4].ToUpperInvariant();
            roomName = $"对战房间-{suffix}";
        }

        //创建房间，Id 由数据库自动生成
        var room = new Rooms.Room
        {
            Name = roomName,
            OwnerId = ownerId
        };

        //把房主加入成员列表
        room.Members.Add(new RoomMember
        {
            AccountId = account.Id,
            Username = account.Username
        });

        _db.Rooms.Add(room);

        //数据库保存
        await _db.SaveChangesAsync();

        //返回响应体。房间ID,房间名字，当前玩家数量，最大玩家数量
        var response = new CreateRoomResponse
        {
            RoomId = room.Id,
            RoomName = room.Name,
            PlayerCount = room.Members.Count,
            MaxPlayers = room.MaxPlayers
        };

        return ApiResponse<CreateRoomResponse>.Success(response);
    }

    public async Task<ApiResponse<RoomListResponse>> GetRoomsAsync()
    {
        //查询房间，按房间 ID 排序，并生成返回给客户端的数据
        var rooms = await _db.Rooms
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

        return ApiResponse<RoomListResponse>.Success(response);
    }

    public async Task<ApiResponse<RoomDetailResponse>> GetRoomDetailAsync(int roomId, int accountId)
    {
        var response = await _db.Rooms
            .AsNoTracking()
            .Where(room => room.Id == roomId)
            .Select(room => new RoomDetailResponse
            {
                RoomId = room.Id,
                RoomName = room.Name,
                OwnerId = room.OwnerId,
                BattleId = room.BattleId,
                MaxPlayers = room.MaxPlayers,
                Members = room.Members
                    .OrderBy(member => member.AccountId)
                    .Select(member => new RoomMemberResponse
                    {
                        AccountId = member.AccountId,
                        SelectedCharacterId = member.SelectedCharacterId,
                        Username = member.Username
                    })
                    .ToArray()
            })
            .SingleOrDefaultAsync();

        if (response == null)
        {
            return ApiResponse<RoomDetailResponse>.Fail(ApiCode.RoomNotFound);
        }

        if (!response.Members.Any(member => member.AccountId == accountId))
        {
            return ApiResponse<RoomDetailResponse>.Fail(ApiCode.RoomNotMember);
        }

        response.PlayerCount = response.Members.Length;

        return ApiResponse<RoomDetailResponse>.Success(response);
    }

    public async Task<ApiResponse<StartBattleResponse>> StartBattleAsync(
        int roomId, int accountId, CancellationToken cancellationToken)
    {
        await using var transaction = await _db.Database
            .BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken);

        var rooms = await _db.Rooms
            .FromSqlInterpolated($"SELECT * FROM `rooms` WHERE `Id` = {roomId} FOR UPDATE")
            .ToListAsync(cancellationToken);
        var room = rooms.SingleOrDefault();

        if (room is null)
            return ApiResponse<StartBattleResponse>.Fail(ApiCode.RoomNotFound);

        if (room.OwnerId != accountId)
            return ApiResponse<StartBattleResponse>.Fail(ApiCode.RoomNotOwner);

        if (room.BattleId is Guid existingBattleId)
        {
            return ApiResponse<StartBattleResponse>.Success(new StartBattleResponse
            {
                RoomId = roomId,
                BattleId = existingBattleId
            });
        }

        var members = await _db.RoomMembers
            .Where(member => member.RoomId == roomId)
            .Select(member => new { member.AccountId, member.SelectedCharacterId })
            .ToArrayAsync(cancellationToken);

        if (members.Length != 2 || members.Length != room.MaxPlayers)
            return ApiResponse<StartBattleResponse>.Fail(ApiCode.RoomNotFull);

        if (members.Any(member => member.SelectedCharacterId is null))
            return ApiResponse<StartBattleResponse>.Fail(ApiCode.RoomCharactersNotSelected);

        if (members.Any(member => !_characterOptions.BattleCharacterIds.Contains(
                member.SelectedCharacterId.GetValueOrDefault())))
            return ApiResponse<StartBattleResponse>.Fail(ApiCode.CharacterCannotBattle);

        var battleId = Guid.NewGuid();
        room.BattleId = battleId;
        room.BattleOutcome = null;
        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        await NotifyRoomMembersChangedAsync(roomId, members
            .Where(member => member.AccountId != accountId)
            .Select(member => member.AccountId));

        return ApiResponse<StartBattleResponse>.Success(new StartBattleResponse
        {
            RoomId = roomId,
            BattleId = battleId
        });
    }

    public async Task<ApiResponse<BattleSettlement>> SettleBattleAsync(
        int roomId, BattleSettlement request, int accountId, CancellationToken cancellationToken)
    {
        if (request.BattleId == Guid.Empty)
            return ApiResponse<BattleSettlement>.Fail(ApiCode.RoomBattleMismatch);

        if (!Enum.IsDefined(request.Outcome))
            return ApiResponse<BattleSettlement>.Fail(ApiCode.InvalidBattleOutcome);

        await using var transaction = await _db.Database
            .BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken);

        var rooms = await _db.Rooms
            .FromSqlInterpolated($"SELECT * FROM `rooms` WHERE `Id` = {roomId} FOR UPDATE")
            .ToListAsync(cancellationToken);
        var room = rooms.SingleOrDefault();
        if (room is null)
            return ApiResponse<BattleSettlement>.Fail(ApiCode.RoomNotFound);

        var memberIds = await _db.RoomMembers
            .Where(member => member.RoomId == roomId)
            .Select(member => member.AccountId)
            .ToArrayAsync(cancellationToken);

        if (!memberIds.Contains(accountId))
            return ApiResponse<BattleSettlement>.Fail(ApiCode.RoomNotMember);

        if (room.BattleId != request.BattleId)
            return ApiResponse<BattleSettlement>.Fail(ApiCode.RoomBattleMismatch);

        // 房间行锁保证同一局只会计入一次，双方重试时都读到已保存的结果。
        if (room.BattleOutcome is BattleOutcome savedOutcome)
        {
            return ApiResponse<BattleSettlement>.Success(new BattleSettlement
            {
                BattleId = request.BattleId,
                Outcome = savedOutcome
            });
        }

        if (memberIds.Length != 2 || !memberIds.Contains(room.OwnerId))
            return ApiResponse<BattleSettlement>.Fail(ApiCode.RoomNotFull);

        if (request.Outcome != BattleOutcome.Draw)
        {
            int guestId = memberIds.Single(id => id != room.OwnerId);
            int winnerId = request.Outcome == BattleOutcome.HostWin ? room.OwnerId : guestId;
            int loserId = request.Outcome == BattleOutcome.HostWin ? guestId : room.OwnerId;
            var updatedAtUtc = DateTime.UtcNow;

            var updatedRows = await _db.Accounts
                .Where(account => account.Id == winnerId || account.Id == loserId)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(account => account.WinCount,
                        account => account.WinCount + (account.Id == winnerId ? 1 : 0))
                    .SetProperty(account => account.LossCount,
                        account => account.LossCount + (account.Id == loserId ? 1 : 0))
                    .SetProperty(account => account.UpdatedAtUtc, updatedAtUtc),
                    cancellationToken);

            if (updatedRows != 2)
                return ApiResponse<BattleSettlement>.Fail(ApiCode.InternalError);
        }

        room.BattleOutcome = request.Outcome;
        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return ApiResponse<BattleSettlement>.Success(request);
    }

    public async Task<ApiResponse<BattleEndedNotification>> EndBattleAsync(
        int roomId, Guid battleId, int accountId, CancellationToken cancellationToken)
    {
        if (battleId == Guid.Empty)
            return ApiResponse<BattleEndedNotification>.Fail(ApiCode.RoomBattleMismatch);

        await using var transaction = await _db.Database
            .BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken);

        var rooms = await _db.Rooms
            .FromSqlInterpolated($"SELECT * FROM `rooms` WHERE `Id` = {roomId} FOR UPDATE")
            .ToListAsync(cancellationToken);
        var room = rooms.SingleOrDefault();

        if (room is null)
            return ApiResponse<BattleEndedNotification>.Fail(ApiCode.RoomNotFound);

        var memberIds = await _db.RoomMembers
            .Where(member => member.RoomId == roomId)
            .Select(member => member.AccountId)
            .ToArrayAsync(cancellationToken);

        if (!memberIds.Contains(accountId))
            return ApiResponse<BattleEndedNotification>.Fail(ApiCode.RoomNotMember);

        var ended = new BattleEndedNotification { RoomId = roomId, BattleId = battleId };

        // 上次请求已提交时，重试仍可让客户端完成返回。
        if (room.BattleId == null)
            return ApiResponse<BattleEndedNotification>.Success(ended);

        if (room.BattleId != battleId)
            return ApiResponse<BattleEndedNotification>.Fail(ApiCode.RoomBattleMismatch);

        room.BattleId = null;
        room.BattleOutcome = null;
        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        var message = new WebSocketMessage<BattleEndedNotification>
        {
            Type = "battle.ended",
            RequestId = "",
            Payload = ended
        };
        foreach (int memberId in memberIds)
        {
            if (memberId != accountId)
                await _connectionManager.TrySendAsync(memberId, message);
        }

        return ApiResponse<BattleEndedNotification>.Success(ended);
    }

    public async Task<ApiResponse<RoomMemberResponse>> SelectCharacterAsync(
        int roomId, int accountId, int characterId, CancellationToken cancellationToken)
    {
        await using var transaction = await _db.Database
            .BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken);

        // 与加入、退出房间共用房间行锁，避免选角与退出同时修改成员记录。
        var rooms = await _db.Rooms
            .FromSqlInterpolated($"SELECT * FROM `rooms` WHERE `Id` = {roomId} FOR UPDATE")
            .AsNoTracking()
            .ToListAsync(cancellationToken);
        var room = rooms.SingleOrDefault();
        if (room is null)
            return ApiResponse<RoomMemberResponse>.Fail(ApiCode.RoomNotFound);

        var member = await _db.RoomMembers.SingleOrDefaultAsync(
            m => m.RoomId == roomId && m.AccountId == accountId, cancellationToken);
        if (member is null)
            return ApiResponse<RoomMemberResponse>.Fail(ApiCode.RoomNotMember);

        if (room.BattleId.HasValue)
            return ApiResponse<RoomMemberResponse>.Fail(ApiCode.RoomBattleAlreadyStarted);

        var ownsCharacter = await _db.PlayerCharacters.AnyAsync(
            c => c.AccountId == accountId && c.CharacterId == characterId && c.Quantity > 0,
            cancellationToken);
        if (!ownsCharacter)
            return ApiResponse<RoomMemberResponse>.Fail(ApiCode.CharacterNotOwned);

        if (!_characterOptions.BattleCharacterIds.Contains(characterId))
            return ApiResponse<RoomMemberResponse>.Fail(ApiCode.CharacterCannotBattle);

        member.SelectedCharacterId = characterId;
        await _db.SaveChangesAsync(cancellationToken);

        var otherMemberIds = await _db.RoomMembers
            .Where(m => m.RoomId == roomId && m.AccountId != accountId)
            .Select(m => m.AccountId)
            .ToArrayAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);
        await NotifyRoomMembersChangedAsync(roomId, otherMemberIds);

        return ApiResponse<RoomMemberResponse>.Success(new RoomMemberResponse
        {
            AccountId = member.AccountId,
            Username = member.Username,
            SelectedCharacterId = member.SelectedCharacterId
        });
    }

    public async Task<ApiResponse<JoinRoomResponse>> JoinRoomAsync(int roomId, int accountId)
    {
        //检验账号是否存在
        var account = await _db.Accounts
            .AsNoTracking()
            .SingleOrDefaultAsync(a => a.Id == accountId);

        if (account is null)
        {
            return ApiResponse<JoinRoomResponse>.Fail(ApiCode.Unauthorized);
        }

        //开启事务
        await using var transaction = await _db.Database
            .BeginTransactionAsync(IsolationLevel.ReadCommitted);

        //查询房间
        var rooms = await _db.Rooms
            .FromSqlInterpolated(
                $"SELECT * FROM `rooms` WHERE `Id` = {roomId} FOR UPDATE")
            .ToListAsync();

        var room = rooms.SingleOrDefault();

        if (room is null)
        {
            return ApiResponse<JoinRoomResponse>.Fail(ApiCode.RoomNotFound);
        }

        //从数据库加载成员列表到房间
        await _db.Entry(room)
            .Collection(r => r.Members)
            .LoadAsync();

        //检查当前玩家是否已加入
        bool alreadyJoined = room.Members
            .Any(member => member.AccountId == accountId);

        if (!alreadyJoined)
        {
            if (room.BattleId.HasValue)
                return ApiResponse<JoinRoomResponse>.Fail(ApiCode.RoomBattleAlreadyStarted);

            //检查房间是否已满
            if (room.Members.Count >= room.MaxPlayers)
            {
                return ApiResponse<JoinRoomResponse>.Fail(ApiCode.RoomFull);
            }

            //将当前玩家加入房间成员列表
            room.Members.Add(new RoomMember
            {
                RoomId = room.Id,
                AccountId = account.Id,
                Username = account.Username
            });

            //保存数据库
            await _db.SaveChangesAsync();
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

        if (!alreadyJoined)
        {
            await NotifyRoomMembersChangedAsync(room.Id, room.Members
                .Where(member => member.AccountId != accountId)
                .Select(member => member.AccountId));
        }

        return ApiResponse<JoinRoomResponse>.Success(response);
    }

    public async Task<ApiResponse<LeaveRoomResponse>> LeaveRoomAsync(int roomId, int accountId)
    {
        //开启事务
        await using var transaction = await _db.Database
            .BeginTransactionAsync(IsolationLevel.ReadCommitted);

        //找到当前要退出的房间
        var rooms = await _db.Rooms
            .FromSqlInterpolated(
                $"SELECT * FROM `rooms` WHERE `Id` = {roomId} FOR UPDATE")
            .ToListAsync();

        var room = rooms.SingleOrDefault();

        if (room is null)
        {
            return ApiResponse<LeaveRoomResponse>.Fail(ApiCode.RoomNotFound);
        }

        //找到当前要退出的玩家
        var member = await _db.RoomMembers.SingleOrDefaultAsync(
            m => m.RoomId == roomId && m.AccountId == accountId);

        if (member is null)
        {
            await transaction.CommitAsync();

            return ApiResponse<LeaveRoomResponse>.Success(new LeaveRoomResponse
            {
                RoomId = roomId,
                RoomDeleted = false
            });
        }

        _db.RoomMembers.Remove(member);

        bool roomDeleted = false;

        if (room.OwnerId == accountId)
        {
            //房主退出时，从其余成员中选出账号 ID 最小的玩家接任
            var nextOwner = await _db.RoomMembers
                .Where(m => m.RoomId == roomId && m.AccountId != accountId)
                .OrderBy(m => m.AccountId)
                .FirstOrDefaultAsync();

            //没有其他成员,就解散房间
            if (nextOwner is null)
            {
                _db.Rooms.Remove(room);
                roomDeleted = true;
            }
            else
            {
                room.OwnerId = nextOwner.AccountId;
            }
        }

        await _db.SaveChangesAsync();

        // 在事务内取得剩余成员，提交成功后再发送通知。
        var remainingMemberIds = roomDeleted
            ? Array.Empty<int>()
            : await _db.RoomMembers
                .Where(m => m.RoomId == roomId && m.AccountId != accountId)
                .Select(m => m.AccountId)
                .ToArrayAsync();

        //提交事务
        await transaction.CommitAsync();

        await NotifyRoomMembersChangedAsync(roomId, remainingMemberIds);

        return ApiResponse<LeaveRoomResponse>.Success(new LeaveRoomResponse
        {
            RoomId = roomId,
            RoomDeleted = roomDeleted
        });
    }
    
    private async Task NotifyRoomMembersChangedAsync(int roomId, IEnumerable<int> memberIds)
    {
        var message = new WebSocketMessage<RoomMembersChangedNotification>
        {
            Type = "room.members.changed",
            RequestId = "",
            Payload = new RoomMembersChangedNotification { RoomId = roomId }
        };

        foreach (var memberId in memberIds)
        {
            await _connectionManager.TrySendAsync(memberId, message);
        }
    }

    public async Task<ApiResponse<RoomChatHistoryResponse>> GetChatHistoryAsync(
        int roomId,
        int accountId,
        CancellationToken cancellationToken = default)
    {
        bool roomExists = await _db.Rooms
            .AnyAsync(room => room.Id == roomId, cancellationToken);

        if (!roomExists)
        {
            return ApiResponse<RoomChatHistoryResponse>.Fail(ApiCode.RoomNotFound);
        }

        bool isMember = await _db.RoomMembers
            .AnyAsync(member => member.RoomId == roomId && member.AccountId == accountId,
                cancellationToken);

        if (!isMember)
        {
            return ApiResponse<RoomChatHistoryResponse>.Fail(ApiCode.RoomNotMember);
        }

        var messages = await _db.RoomChatMessages
            .AsNoTracking()
            .Where(message => message.RoomId == roomId)
            .OrderByDescending(message => message.Id)
            .Take(50)
            .Select(message => new RoomChatNotification
            {
                MessageId = message.Id,
                RoomId = message.RoomId,
                SenderId = message.SenderId,
                SenderUsername = message.SenderUsername,
                Content = message.Content,
                SentAtUtc = message.SentAtUtc
            })
            .ToArrayAsync(cancellationToken);

        // 先取最新 50 条，再按从旧到新的顺序展示。
        Array.Reverse(messages);

        // MySQL datetime 不保存时区，读取后恢复 UTC 标记。
        foreach (var message in messages)
        {
            message.SentAtUtc = DateTime.SpecifyKind(message.SentAtUtc, DateTimeKind.Utc);
        }

        return ApiResponse<RoomChatHistoryResponse>.Success(new RoomChatHistoryResponse
        {
            Messages = messages
        });
    }

    public async Task<bool> SendChatAsync(
        int accountId,
        SendRoomChatRequest request,
        CancellationToken cancellationToken = default)
    {
        string content = request.Content?.Trim() ?? "";
        
        if (request.RoomId <= 0 ||
            content.Length == 0 ||
            content.Length > 200)
        {
            return false;
        }

        //查询房间成员
        var members = await _db.RoomMembers
            .AsNoTracking()
            .Where(member => member.RoomId == request.RoomId)
            .ToArrayAsync(cancellationToken);

        var sender = members.SingleOrDefault(
            member => member.AccountId == accountId);

        if (sender == null)
            return false;

        var chatMessage = new RoomChatMessage
        {
            RoomId = request.RoomId,
            SenderId = sender.AccountId,
            SenderUsername = sender.Username,
            Content = content,
            SentAtUtc = DateTime.UtcNow
        };

        // 先保存消息，只有保存成功后才广播。
        _db.RoomChatMessages.Add(chatMessage);
        await _db.SaveChangesAsync(cancellationToken);

        var notification = new RoomChatNotification
        {
            MessageId = chatMessage.Id,
            RoomId = chatMessage.RoomId,
            SenderId = chatMessage.SenderId,
            SenderUsername = chatMessage.SenderUsername,
            Content = chatMessage.Content,
            SentAtUtc = chatMessage.SentAtUtc
        };

        var message = new WebSocketMessage<RoomChatNotification>
        {
            Type = "room.chat.received",
            RequestId = "",
            Payload = notification
        };

        //包括发送者在内,向所有在线房间成员广播。
        var sendTasks = members.Select(member =>
            _connectionManager.TrySendAsync(
                member.AccountId,
                message,
                cancellationToken));

        await Task.WhenAll(sendTasks);

        return true;
    }
}

using System.Data;
using game_vs_backend.Common.Contracts;
using game_vs_backend.Common.WebSockets;
using game_vs_backend.Features.Character;
using game_vs_backend.Features.Room;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace game_vs_backend.Features.Battle;

/// <summary>
/// 处理房间对局的创建、结算和结束流程。
/// </summary>
public class BattleService
{
    private readonly GameDbContext _db;
    private readonly WebSocketConnectionManager _connectionManager;
    private readonly CharacterOptions _characterOptions;

    public BattleService(GameDbContext db, WebSocketConnectionManager connectionManager,
        IOptions<CharacterOptions> characterOptions)
    {
        _db = db;
        _connectionManager = connectionManager;
        _characterOptions = characterOptions.Value;
    }

    /// <summary>
    /// 验证房间状态并创建对局。
    /// </summary>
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

        await RoomMemberNotifications.SendChangedAsync(_connectionManager, roomId, members
            .Where(member => member.AccountId != accountId)
            .Select(member => member.AccountId));

        return ApiResponse<StartBattleResponse>.Success(new StartBattleResponse
        {
            RoomId = roomId,
            BattleId = battleId
        });
    }

    /// <summary>
    /// 处理对局结果与战绩结算。
    /// </summary>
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

    /// <summary>
    /// 结束房间当前对局并通知房间成员。
    /// </summary>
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
            Payload = ended
        };
        foreach (int memberId in memberIds)
        {
            if (memberId != accountId)
                await _connectionManager.TrySendAsync(memberId, message);
        }

        return ApiResponse<BattleEndedNotification>.Success(ended);
    }

    /// <summary>
    /// 查询当前账号的战绩信息。
    /// </summary>
    public async Task<ApiResponse<BattleRecordResponse>> GetBattleRecordAsync(
        int accountId, CancellationToken cancellationToken)
    {
        var record = await _db.Accounts
            .Where(account => account.Id == accountId)
            .Select(account => new BattleRecordResponse
            {
                WinCount = account.WinCount,
                LossCount = account.LossCount
            })
            .SingleOrDefaultAsync(cancellationToken);

        return record is null
            ? ApiResponse<BattleRecordResponse>.Fail(ApiCode.Unauthorized)
            : ApiResponse<BattleRecordResponse>.Success(record);
    }
}

using System.Data;
using game_vs_backend.Common.Contracts;
using game_vs_backend.Features.Character;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace game_vs_backend.Features.Gacha;

/// <summary>
/// 在事务中处理抽卡、角色发放和金币扣除。
/// </summary>
public class GachaService
{
    private readonly GameDbContext _db;
    private readonly IOptions<GachaOptions> _options;

    public GachaService(GameDbContext db, IOptions<GachaOptions> options)
    {
        _db = db;
        _options = options;
    }

    /// <summary>
    /// 在事务中检查余额和角色持有情况，抽取角色并扣除金币。
    /// </summary>
    public async Task<ApiResponse<GachaDrawResponse>> DrawAsync(int accountId)
    {
        //获取卡池配置
        var pool = _options.Value;

        if (pool.DrawCost <= 0 ||
            pool.CharacterIds is not { Length: > 0 } ||
            pool.FallbackCharacterId <= 0 ||
            pool.CharacterIds.Contains(pool.FallbackCharacterId))
        {
            return ApiResponse<GachaDrawResponse>.Fail(ApiCode.InternalError);
        }

        //开启事务
        // 将金币扣除与角色发放放在同一事务中提交。
        await using var transaction = await _db.Database
            .BeginTransactionAsync(IsolationLevel.ReadCommitted);

        //查找账号
        var accounts = await _db.Accounts
            .FromSqlInterpolated(
                $"SELECT * FROM `accounts` WHERE `Id` = {accountId} FOR UPDATE")
            .ToListAsync();

        var account = accounts.SingleOrDefault();

        if (account is null)
        {
            return ApiResponse<GachaDrawResponse>.Fail(ApiCode.Unauthorized);
        }

        var ownedIds = await _db.PlayerCharacters
            .Where(character => character.AccountId == accountId)
            .Select(character => character.CharacterId)
            .ToArrayAsync();
        //排除已拥有的角色
        // 从配置卡池中排除当前账号已经拥有的角色。
        var availableIds = pool.CharacterIds.Except(ownedIds).ToArray();

        if (account.Coins < pool.DrawCost)
        {
            return ApiResponse<GachaDrawResponse>.Fail(ApiCode.InsufficientCoins);
        }

        //还有未拥有的正式角色就随机抽取,集齐后固定发棍木
        int characterId = availableIds.Length > 0
            ? availableIds[Random.Shared.Next(availableIds.Length)]
            : pool.FallbackCharacterId;

        var ownedCharacter = await _db.PlayerCharacters.SingleOrDefaultAsync(
            character => character.AccountId == accountId &&
                         character.CharacterId == characterId);

        if (ownedCharacter is null)
        {
            _db.PlayerCharacters.Add(new PlayerCharacter
            {
                AccountId = accountId,
                CharacterId = characterId,
                AcquiredAtUtc = DateTime.UtcNow,
                Quantity = 1
            });
        }
        else
        {
            ownedCharacter.Quantity += 1;
        }

        account.Coins -= pool.DrawCost;

        //保存数据库
        await _db.SaveChangesAsync();
        //结束事务
        await transaction.CommitAsync();

        return ApiResponse<GachaDrawResponse>.Success(new GachaDrawResponse
        {
            CharacterId = characterId,
            Coins = account.Coins
        });
    }
}

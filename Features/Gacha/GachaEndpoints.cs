using System.Data;
using System.Security.Claims;
using game_vs_backend.Common.Responses;
using game_vs_backend.Features.Character;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace game_vs_backend.Features.Gacha;

public static class GachaEndpoints
{
    public static void MapGachaEndpoints(this WebApplication app)
    {
        app.MapPost("/api/gacha/draw", Draw)
            .RequireAuthorization();
    }
    
    private static async Task<IResult> Draw(ClaimsPrincipal user,
        IOptions<GachaOptions> options,
        GameDbContext db)
    {
        //从JWT令牌读取当前账号ID
        if (!int.TryParse(user.FindFirst("sub")?.Value, out var accountId))
        {
            return Results.Ok(
                ApiResponse<GachaDrawResponse>.Fail(ApiCode.Unauthorized));
        }
        
        //获取卡池配置
        var pool = options.Value;
        
        if (pool.DrawCost <= 0 ||
            pool.CharacterIds is not { Length: > 0 } ||
            pool.FallbackCharacterId <= 0 ||
            pool.CharacterIds.Contains(pool.FallbackCharacterId))
        {
            return Results.Ok(
                ApiResponse<GachaDrawResponse>.Fail(ApiCode.InternalError));
        }
        
        //开启事务
        await using var transaction = await db.Database
            .BeginTransactionAsync(IsolationLevel.ReadCommitted);

        //查找账号
        var accounts = await db.Accounts
            .FromSqlInterpolated(
                $"SELECT * FROM `accounts` WHERE `Id` = {accountId} FOR UPDATE")
            .ToListAsync();

        var account = accounts.SingleOrDefault();
        
        if (account is null)
        {
            return Results.Ok(
                ApiResponse<GachaDrawResponse>.Fail(ApiCode.Unauthorized));
        }
        
        var ownedIds = await db.PlayerCharacters
            .Where(character => character.AccountId == accountId)
            .Select(character => character.CharacterId)
            .ToArrayAsync();
        //排除已拥有的角色
        var availableIds = pool.CharacterIds.Except(ownedIds).ToArray();
        
        if (account.Coins < pool.DrawCost)
        {
            return Results.Ok(
                ApiResponse<GachaDrawResponse>.Fail(ApiCode.InsufficientCoins));
        }

        //还有未拥有的正式角色就随机抽取,集齐后固定发棍木
        int characterId = availableIds.Length > 0
            ? availableIds[Random.Shared.Next(availableIds.Length)]
            : pool.FallbackCharacterId;

        var ownedCharacter = await db.PlayerCharacters.SingleOrDefaultAsync(
            character => character.AccountId == accountId &&
                         character.CharacterId == characterId);

        if (ownedCharacter is null)
        {
            db.PlayerCharacters.Add(new PlayerCharacter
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
        await db.SaveChangesAsync();
        //结束事务
        await transaction.CommitAsync();
        
        return Results.Ok(
            ApiResponse<GachaDrawResponse>.Success(new GachaDrawResponse
            {
                CharacterId = characterId,
                Coins = account.Coins
        }));
    }
}
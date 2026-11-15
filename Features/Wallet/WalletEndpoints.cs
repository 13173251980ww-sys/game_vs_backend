using System.Security.Claims;
using game_vs_backend.Common.Responses;
using Microsoft.EntityFrameworkCore;

namespace game_vs_backend.Features.Wallet;

public static class WalletEndpoints
{
    public static void MapWalletEndpoints(this WebApplication app)
    {
        app.MapGet("/api/wallet", GetCoins)
            .RequireAuthorization();
        
        app.MapPost("/api/wallet", AddCoins)
            .RequireAuthorization();
    }
    
    private static async Task<IResult> GetCoins(
        ClaimsPrincipal user,
        GameDbContext db)
    {
        //从JWT读取当前账号的ID
        if (!int.TryParse(user.FindFirst("sub")?.Value, out var accountId))
        {
            return Results.Ok(
                ApiResponse<WalletResponse>.Fail(ApiCode.Unauthorized));
        }
        
        //查询金钱
        var wallet = await db.Accounts
            .Where(account => account.Id == accountId)
            .Select(account => new WalletResponse
            {
                Coins = account.Coins
            })
            .SingleOrDefaultAsync();
        
        if (wallet is null)
        {
            return Results.Ok(
                ApiResponse<WalletResponse>.Fail(ApiCode.Unauthorized));
        }
        
        return Results.Ok(ApiResponse<WalletResponse>.Success(wallet));
    }
    
    private static async Task<IResult> AddCoins(
        ClaimsPrincipal user,
        GameDbContext db)
    {
        //从JWT令牌获取ID
        if (!int.TryParse(user.FindFirst("sub")?.Value, out var accountId))
        {
            return Results.Ok(
                ApiResponse<WalletResponse>.Fail(ApiCode.Unauthorized));
        }

        const int coinsToGrant = 100;

        //增加余额
        var updatedRows = await db.Accounts
            .Where(account => account.Id == accountId)
            .ExecuteUpdateAsync(setters => setters.SetProperty(
                account => account.Coins,
                account => account.Coins + coinsToGrant));

        if (updatedRows == 0)
        {
            return Results.Ok(
                ApiResponse<WalletResponse>.Fail(ApiCode.Unauthorized));
        }

        return await GetCoins(user, db);
    }
}
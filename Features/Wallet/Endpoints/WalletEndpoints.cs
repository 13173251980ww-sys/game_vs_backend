using game_vs_backend.Common.Authentication;

namespace game_vs_backend.Features.Wallet;

/// <summary>
/// 注册钱包相关 HTTP 接口。
/// </summary>
public static class WalletEndpoints
{
    /// <summary>
    /// 注册钱包 HTTP 路由。
    /// </summary>
    public static void MapWalletEndpoints(this WebApplication app)
    {
        app.MapGet("/api/wallet", GetCoins)
            .RequireAuthorization();

        app.MapPost("/api/wallet", AddCoins)
            .RequireAuthorization();
    }

    /// <summary>
    /// 获取当前用户的金币余额。
    /// </summary>
    private static async Task<IResult> GetCoins(
        CurrentUser currentUser,
        WalletService walletService)
    {
        var response = await walletService.GetCoinsAsync(currentUser.AccountId);

        return Results.Ok(response);
    }

    /// <summary>
    /// 处理当前用户的金币增加请求。
    /// </summary>
    private static async Task<IResult> AddCoins(
        CurrentUser currentUser,
        WalletService walletService)
    {
        var response = await walletService.AddCoinsAsync(currentUser.AccountId);

        return Results.Ok(response);
    }
}

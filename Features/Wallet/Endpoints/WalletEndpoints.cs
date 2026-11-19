using game_vs_backend.Common.Authentication;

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
        CurrentUser currentUser,
        WalletService walletService)
    {
        var response = await walletService.GetCoinsAsync(currentUser.AccountId);

        return Results.Ok(response);
    }

    private static async Task<IResult> AddCoins(
        CurrentUser currentUser,
        WalletService walletService)
    {
        var response = await walletService.AddCoinsAsync(currentUser.AccountId);

        return Results.Ok(response);
    }
}

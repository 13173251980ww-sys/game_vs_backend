using game_vs_backend.Common.Authentication;

namespace game_vs_backend.Features.Gacha;

public static class GachaEndpoints
{
    public static void MapGachaEndpoints(this WebApplication app)
    {
        app.MapPost("/api/gacha/draw", Draw)
            .RequireAuthorization();
    }

    private static async Task<IResult> Draw(
        CurrentUser currentUser,
        GachaService gachaService)
    {
        var response = await gachaService.DrawAsync(currentUser.AccountId);

        return Results.Ok(response);
    }
}

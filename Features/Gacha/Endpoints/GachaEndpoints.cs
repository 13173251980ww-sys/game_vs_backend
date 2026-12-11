using game_vs_backend.Common.Authentication;

namespace game_vs_backend.Features.Gacha;

/// <summary>
/// 注册抽卡接口。
/// </summary>
public static class GachaEndpoints
{
    /// <summary>
    /// 注册抽卡 HTTP 路由。
    /// </summary>
    public static void MapGachaEndpoints(this WebApplication app)
    {
        app.MapPost("/api/gacha/draw", Draw)
            .RequireAuthorization();
    }

    /// <summary>
    /// 调用抽卡业务并返回结果。
    /// </summary>
    private static async Task<IResult> Draw(
        CurrentUser currentUser,
        GachaService gachaService)
    {
        var response = await gachaService.DrawAsync(currentUser.AccountId);

        return Results.Ok(response);
    }
}

using game_vs_backend.Common.Authentication;

namespace game_vs_backend.Features.Battle.Endpoints;

/// <summary>
/// 注册战斗相关 HTTP 接口。
/// </summary>
public static class BattleEndpoints
{
    /// <summary>
    /// 注册战斗相关 HTTP 路由。
    /// </summary>
    public static void MapBattleEndpoints(this WebApplication app)
    {
        var battle = app.MapGroup("/api/rooms/{roomId:int}/battle")
            .RequireAuthorization();

        battle.MapPost("/start", StartBattle);
        battle.MapPost("/settle", SettleBattle);
        battle.MapPost("/end", EndBattle);

        app.MapGet("/api/auth/me/battle-record", GetBattleRecord)
            .RequireAuthorization();
    }

    /// <summary>
    /// 处理房主发起的开始对局请求。
    /// </summary>
    private static async Task<IResult> StartBattle(
        int roomId,
        CurrentUser currentUser,
        BattleService battleService,
        CancellationToken cancellationToken)
    {
        var response = await battleService.StartBattleAsync(
            roomId, currentUser.AccountId, cancellationToken);

        return Results.Ok(response);
    }

    /// <summary>
    /// 处理对局结算请求。
    /// </summary>
    private static async Task<IResult> SettleBattle(
        int roomId,
        BattleSettlement request,
        CurrentUser currentUser,
        BattleService battleService,
        CancellationToken cancellationToken)
    {
        var response = await battleService.SettleBattleAsync(
            roomId, request, currentUser.AccountId, cancellationToken);

        return Results.Ok(response);
    }

    /// <summary>
    /// 处理结束对局并返回房间的请求。
    /// </summary>
    private static async Task<IResult> EndBattle(
        int roomId,
        EndBattleRequest request,
        CurrentUser currentUser,
        BattleService battleService,
        CancellationToken cancellationToken)
    {
        var response = await battleService.EndBattleAsync(
            roomId, request.BattleId, currentUser.AccountId, cancellationToken);

        return Results.Ok(response);
    }

    /// <summary>
    /// 查询当前用户的战绩。
    /// </summary>
    private static async Task<IResult> GetBattleRecord(
        CurrentUser currentUser,
        BattleService battleService,
        CancellationToken cancellationToken)
    {
        var response = await battleService.GetBattleRecordAsync(
            currentUser.AccountId, cancellationToken);

        return Results.Ok(response);
    }
}

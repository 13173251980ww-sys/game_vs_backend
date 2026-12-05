using game_vs_backend.Common.Authentication;

namespace game_vs_backend.Features.Battle.Endpoints;

public static class BattleEndpoints
{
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

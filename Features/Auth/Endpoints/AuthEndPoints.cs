using game_vs_backend.Common.Authentication;

namespace game_vs_backend.Features.Auth;

public static class AuthEndPoints
{
    public static void MapAuthEndpoints(this WebApplication app)
    {
        app.MapPost("/api/auth/register", Register);
        app.MapPost("/api/auth/login", Login);
        app.MapGet("/api/auth/me/battle-record", GetBattleRecord)
            .RequireAuthorization();
        app.MapPost("/api/auth/change-password", ChangePassword)
            .RequireAuthorization();
    }

    private static async Task<IResult> Register(RegisterRequest request, AuthService authService)
    {
        var response = await authService.RegisterAsync(request);

        return response.Code == "00000"
            ? Results.Json(response, statusCode: StatusCodes.Status201Created)
            : Results.Ok(response);
    }

    private static async Task<IResult> Login(LoginRequest request, AuthService authService)
    {
        var response = await authService.LoginAsync(request);
        return Results.Ok(response);
    }

    private static async Task<IResult> GetBattleRecord(
        CurrentUser currentUser,
        AuthService authService,
        CancellationToken cancellationToken)
    {
        var response = await authService.GetBattleRecordAsync(currentUser.AccountId, cancellationToken);
        return Results.Ok(response);
    }

    private static async Task<IResult> ChangePassword(
        ChangePasswordRequest request,
        CurrentUser currentUser,
        AuthService authService,
        CancellationToken cancellationToken)
    {
        var response = await authService.ChangePasswordAsync(
            request, currentUser.AccountId, cancellationToken);

        return Results.Ok(response);
    }
}

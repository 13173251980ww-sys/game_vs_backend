namespace game_vs_backend.Features.Auth;

public static class AuthEndPoints
{
    public static void MapAuthEndpoints(this WebApplication app)
    {
        app.MapPost("/api/auth/register", Register);
        app.MapPost("/api/auth/login", Login);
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
}

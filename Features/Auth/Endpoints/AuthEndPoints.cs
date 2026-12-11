using game_vs_backend.Common.Authentication;

namespace game_vs_backend.Features.Auth;

/// <summary>
/// 注册账号认证相关的 HTTP 接口。
/// </summary>
public static class AuthEndPoints
{
    /// <summary>
    /// 注册账号认证相关的 HTTP 路由。
    /// </summary>
    public static void MapAuthEndpoints(this WebApplication app)
    {
        app.MapPost("/api/auth/register", Register);
        app.MapPost("/api/auth/login", Login);
        app.MapPost("/api/auth/change-password", ChangePassword)
            .RequireAuthorization();
    }

    /// <summary>
    /// 调用注册服务并返回业务响应。
    /// </summary>
    private static async Task<IResult> Register(RegisterRequest request, AuthService authService)
    {
        var response = await authService.RegisterAsync(request);

        return response.Code == "00000"
            ? Results.Json(response, statusCode: StatusCodes.Status201Created)
            : Results.Ok(response);
    }

    /// <summary>
    /// 调用登录服务并返回业务响应。
    /// </summary>
    private static async Task<IResult> Login(LoginRequest request, AuthService authService)
    {
        var response = await authService.LoginAsync(request);
        return Results.Ok(response);
    }

    /// <summary>
    /// 使用当前用户身份处理密码修改请求。
    /// </summary>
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

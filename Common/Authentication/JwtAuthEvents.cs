using game_vs_backend.Common.Contracts;
using Microsoft.AspNetCore.Authentication.JwtBearer;

namespace game_vs_backend.Common.Authentication;

public class JwtAuthEvents : JwtBearerEvents
{
    private readonly CurrentUser _currentUser;

    public JwtAuthEvents(CurrentUser currentUser)
    {
        _currentUser = currentUser;
    }

    public override Task TokenValidated(TokenValidatedContext context)
    {
        var sub = context.Principal?.FindFirst("sub")?.Value;

        if (!int.TryParse(sub, out var accountId) || accountId <= 0)
        {
            context.Fail("令牌中的账号 ID 无效");
            return Task.CompletedTask;
        }

        _currentUser.AccountId = accountId;

        return Task.CompletedTask;
    }

    public override Task Challenge(JwtBearerChallengeContext context)
    {
        context.HandleResponse();

        context.Response.StatusCode = StatusCodes.Status200OK;

        return context.Response.WriteAsJsonAsync(
            ApiResponse<object>.Fail(ApiCode.Unauthorized),
            cancellationToken: context.HttpContext.RequestAborted);
    }
}
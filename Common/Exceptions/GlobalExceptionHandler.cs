namespace game_vs_backend.Common.Exceptions;

using Contracts;
using Features.Auth;
using Microsoft.AspNetCore.Diagnostics;

public sealed class GlobalExceptionHandler(
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext context,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is DuplicateUsernameException)
        {
            context.Response.StatusCode = StatusCodes.Status409Conflict;
            await context.Response.WriteAsJsonAsync(
                ApiResponse<object>.Fail(ApiCode.UsernameAlreadyExists),
                cancellationToken);

            return true;
        }
        
        logger.LogError(exception, "处理请求时发生未预期的异常");
        
        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        await context.Response.WriteAsJsonAsync(
            ApiResponse<object>.Fail(ApiCode.InternalError),
            cancellationToken);

        return true;
    }
}
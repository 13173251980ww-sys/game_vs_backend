using game_vs_backend.Common.Authentication;
using game_vs_backend.Features.Friend.Services;

namespace game_vs_backend.Features.Friend.Endpoints;

/// <summary>
/// 注册好友搜索、申请处理与列表查询接口。
/// </summary>
public static class FriendEndpoints
{
    /// <summary>
    /// 注册需要认证的好友业务路由。
    /// </summary>
    public static void MapFriendpoints(this WebApplication app)
    {
        app.MapGet("/api/friends/search", SearchPlayers).RequireAuthorization();

        app.MapPost("/api/friends/requests", SendRequest).RequireAuthorization();

        app.MapGet("/api/friends/requests", GetRequests).RequireAuthorization();

        app.MapPost("/api/friends/requests/{requestId:int}/accept", AcceptRequest).RequireAuthorization();

        app.MapPost("/api/friends/requests/{requestId:int}/reject", RejectRequest).RequireAuthorization();

        app.MapGet("/api/friends", GetFriends).RequireAuthorization();
    }

    /// <summary>
    /// 按关键字搜索玩家。
    /// </summary>
    private static async Task<IResult> SearchPlayers(
        string? keyword,
        CurrentUser currentUser,
        FriendService friendService)
    {
        var response = await friendService.SearchPlayersAsync(keyword, currentUser.AccountId);

        return Results.Ok(response);
    }

    /// <summary>
    /// 为当前用户发起好友申请。
    /// </summary>
    private static async Task<IResult> SendRequest(
        SendFriendRequest request,
        CurrentUser currentUser,
        FriendService friendService)
    {
        var response = await friendService.SendRequestAsync(request, currentUser.AccountId);

        return Results.Ok(response);
    }

    /// <summary>
    /// 获取当前用户收到的好友申请。
    /// </summary>
    private static async Task<IResult> GetRequests(
        CurrentUser currentUser,
        FriendService friendService)
    {
        var response = await friendService.GetRequestsAsync(currentUser.AccountId);

        return Results.Ok(response);
    }

    /// <summary>
    /// 同意指定好友申请。
    /// </summary>
    private static async Task<IResult> AcceptRequest(
        int requestId,
        CurrentUser currentUser,
        FriendService friendService)
    {
        var response = await friendService.AcceptRequestAsync(requestId, currentUser.AccountId);

        return Results.Ok(response);
    }

    /// <summary>
    /// 拒绝指定好友申请。
    /// </summary>
    private static async Task<IResult> RejectRequest(
        int requestId,
        CurrentUser currentUser,
        FriendService friendService)
    {
        var response = await friendService.RejectRequestAsync(requestId, currentUser.AccountId);

        return Results.Ok(response);
    }

    /// <summary>
    /// 获取当前用户的好友列表。
    /// </summary>
    private static async Task<IResult> GetFriends(
        CurrentUser currentUser,
        FriendService friendService)
    {
        var response = await friendService.GetFriendsAsync(currentUser.AccountId);

        return Results.Ok(response);
    }
}

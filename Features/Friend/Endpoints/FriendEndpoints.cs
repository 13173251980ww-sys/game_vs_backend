using game_vs_backend.Common.Authentication;
using game_vs_backend.Features.Friend.Services;

namespace game_vs_backend.Features.Friend.Endpoints;

public static class FriendEndpoints
{
    public static void MapFriendpoints(this WebApplication app)
    {
        app.MapGet("/api/friends/search", SearchPlayers).RequireAuthorization();

        app.MapPost("/api/friends/requests", SendRequest).RequireAuthorization();

        app.MapGet("/api/friends/requests", GetRequests).RequireAuthorization();

        app.MapPost("/api/friends/requests/{requestId:int}/accept", AcceptRequest).RequireAuthorization();

        app.MapPost("/api/friends/requests/{requestId:int}/reject", RejectRequest).RequireAuthorization();

        app.MapGet("/api/friends", GetFriends).RequireAuthorization();
    }

    private static async Task<IResult> SearchPlayers(
        string? keyword,
        CurrentUser currentUser,
        FriendService friendService)
    {
        var response = await friendService.SearchPlayersAsync(keyword, currentUser.AccountId);

        return Results.Ok(response);
    }

    private static async Task<IResult> SendRequest(
        SendFriendRequest request,
        CurrentUser currentUser,
        FriendService friendService)
    {
        var response = await friendService.SendRequestAsync(request, currentUser.AccountId);

        return Results.Ok(response);
    }

    private static async Task<IResult> GetRequests(
        CurrentUser currentUser,
        FriendService friendService)
    {
        var response = await friendService.GetRequestsAsync(currentUser.AccountId);

        return Results.Ok(response);
    }

    private static async Task<IResult> AcceptRequest(
        int requestId,
        CurrentUser currentUser,
        FriendService friendService)
    {
        var response = await friendService.AcceptRequestAsync(requestId, currentUser.AccountId);

        return Results.Ok(response);
    }

    private static async Task<IResult> RejectRequest(
        int requestId,
        CurrentUser currentUser,
        FriendService friendService)
    {
        var response = await friendService.RejectRequestAsync(requestId, currentUser.AccountId);

        return Results.Ok(response);
    }

    private static async Task<IResult> GetFriends(
        CurrentUser currentUser,
        FriendService friendService)
    {
        var response = await friendService.GetFriendsAsync(currentUser.AccountId);

        return Results.Ok(response);
    }
}

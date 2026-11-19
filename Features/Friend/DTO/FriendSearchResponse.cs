namespace game_vs_backend.Features.Friend;

public class FriendSearchResponse
{
    public FriendSearchItem[] Players { get; set; } = [];
}

public class FriendSearchItem
{
    public int AccountId { get; set; }
    public string Username { get; set; } = "";
}
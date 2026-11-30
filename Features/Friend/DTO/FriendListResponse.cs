namespace game_vs_backend.Features.Friend;

public class FriendListResponse
{
    public FriendListItem[] Friends { get; set; } = [];
}

public class FriendListItem
{
    public int AccountId { get; set; }

    public string Username { get; set; } = string.Empty;
    public int WinCount { get; set; }
    public int LossCount { get; set; }
}

namespace game_vs_backend.Features.Friend;

public class GetFriendResponse
{
    public FriendRequestItem[] Requests { get; set; } = [];
}

public class FriendRequestItem
{
    public int RequestId { get; set; }
    public int SenderId { get; set; }
    public string SenderUsername { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; }
}
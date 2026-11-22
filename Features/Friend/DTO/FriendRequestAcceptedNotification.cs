namespace game_vs_backend.Features.Friend;

public class FriendRequestAcceptedNotification
{
    public int FriendRequestId { get; set; }

    public int FriendId { get; set; }

    public string FriendUsername { get; set; } = "";
}

namespace game_vs_backend.Features.Friend;

public class SendFriendResponse
{
    public int RequestId { get; set; }
    public int SenderId { get; set; }
    public int ReceiverId { get; set; }
}
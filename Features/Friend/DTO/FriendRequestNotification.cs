namespace game_vs_backend.Common.WebSockets;

public class FriendRequestNotification
{
    public int FriendRequestId { get; set; }
    
    public int SenderId { get; set; }
    
    public string SenderUsername { get; set; } = "";
}
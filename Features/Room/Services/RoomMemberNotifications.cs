using game_vs_backend.Common.Contracts;
using game_vs_backend.Common.WebSockets;
using game_vs_backend.Features.Rooms;

namespace game_vs_backend.Features.Room;

/// <summary>
/// 向房间成员推送成员变化通知。
/// </summary>
internal static class RoomMemberNotifications
{
    /// <summary>
    /// 向指定成员推送房间成员变化通知。
    /// </summary>
    internal static async Task SendChangedAsync(
        WebSocketConnectionManager connectionManager, int roomId, IEnumerable<int> memberIds)
    {
        var message = new WebSocketMessage<RoomMembersChangedNotification>
        {
            Type = "room.members.changed",
            Payload = new RoomMembersChangedNotification { RoomId = roomId }
        };

        foreach (var memberId in memberIds)
        {
            await connectionManager.TrySendAsync(memberId, message);
        }
    }
}

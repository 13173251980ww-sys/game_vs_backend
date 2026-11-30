using game_vs_backend.Common.Contracts;
using game_vs_backend.Common.WebSockets;
using game_vs_backend.Features.Rooms;

namespace game_vs_backend.Features.Room;

internal static class RoomMemberNotifications
{
    internal static async Task SendChangedAsync(
        WebSocketConnectionManager connectionManager, int roomId, IEnumerable<int> memberIds)
    {
        var message = new WebSocketMessage<RoomMembersChangedNotification>
        {
            Type = "room.members.changed",
            RequestId = "",
            Payload = new RoomMembersChangedNotification { RoomId = roomId }
        };

        foreach (var memberId in memberIds)
        {
            await connectionManager.TrySendAsync(memberId, message);
        }
    }
}

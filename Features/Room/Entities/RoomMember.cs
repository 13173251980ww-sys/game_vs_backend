using System.Text.Json.Serialization;

namespace game_vs_backend.Features.Rooms;

public class RoomMember
{
    [JsonIgnore]
    public int RoomId { get; set; }// 外键，表示该成员属于哪个房间。返回 JSON 时隐藏，沿用现有 members 的响应格式。
    public int AccountId { get; set; }
    public int? SelectedCharacterId { get; set; }
    public string Username { get; set; } = "";
}

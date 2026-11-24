namespace game_vs_backend.Features.Rooms;

public class RoomDetailResponse
{
    public int RoomId { get; set; }

    public string RoomName { get; set; } = "";

    public int OwnerId { get; set; }

    public Guid? BattleId { get; set; }
    public int PlayerCount { get; set; }

    public int MaxPlayers { get; set; }

    public RoomMemberResponse[] Members { get; set; } =
        Array.Empty<RoomMemberResponse>();
}

public class RoomMemberResponse
{
    public int AccountId { get; set; }

    public int? SelectedCharacterId { get; set; }

    public string Username { get; set; } = "";
}

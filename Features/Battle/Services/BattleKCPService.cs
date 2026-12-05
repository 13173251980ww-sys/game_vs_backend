using GameVs.Battle.Protocol;
using Google.Protobuf;
using kcp2k;

namespace game_vs_backend.Features.Battle;

public class BattleKCPService : BackgroundService
{
    private const int HostPlayerId = 1;
    private const int GuestPlayerId = 2;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var joinedBattles = new Dictionary<int, (Guid BattleId, bool IsReady, int PlayerId)>();
        var startedBattles = new HashSet<Guid>();
        var inputsByFrame = new Dictionary<(Guid BattleId, uint FrameIndex), FrameData>();
        
        KcpServer? server = null;
        server = new KcpServer(
            id => Console.WriteLine($"客户端已连接:{id}"),
            (id, data, channel) =>
            {
                var message =BattleClientMessage.Parser.ParseFrom(data.Array!, data.Offset, data.Count);

                switch (message.PayloadCase)
                {
                    case BattleClientMessage.PayloadOneofCase.Join:
                    {
                        var join = message.Join;

                        if (!join.HasIsRoomHost ||
                            !Guid.TryParse(join.BattleId, out var battleId) ||
                            battleId == Guid.Empty)
                        {
                            return;
                        }

                        int playerId = join.IsRoomHost ? HostPlayerId : GuestPlayerId;
                        if (joinedBattles.Values.Any(entry => entry.BattleId == battleId && entry.PlayerId == playerId) ||
                            !joinedBattles.TryAdd(id, (battleId, false, playerId)))
                        {
                            return;
                        }

                        string seat = join.IsRoomHost ? "房主" : "客人";
                        Console.WriteLine($"连接 {id} 以{seat}席位加入对局 {battleId}");
                        break;
                    }
                    case BattleClientMessage.PayloadOneofCase.Ready:
                    {
                        if (!Guid.TryParse(message.Ready.BattleId, out var battleId) ||
                            !joinedBattles.TryGetValue(id, out var joined) ||
                            joined.BattleId != battleId ||
                            joined.IsReady)
                        {
                            return;
                        }

                        joinedBattles[id] = (battleId, true, joined.PlayerId);

                        var readyPlayers = joinedBattles
                            .Where(entry => entry.Value.BattleId == battleId && entry.Value.IsReady)
                            .ToArray();

                        if (readyPlayers.Length != 2)
                            return;
                        
                        if (!startedBattles.Add(battleId))
                            return;

                        var serverMessage = new BattleServerMessage
                        {
                            Start = new BattleStart { BattleId = battleId.ToString("D") }
                        };
                        var bytes = new ArraySegment<byte>(serverMessage.ToByteArray());

                        foreach (var player in readyPlayers)
                            server?.Send(player.Key, bytes, KcpChannel.Reliable);

                        break;
                    }
                    case BattleClientMessage.PayloadOneofCase.Input:
                    {
                        if (!joinedBattles.TryGetValue(id, out var connection) ||
                            !connection.IsReady ||
                            !startedBattles.Contains(connection.BattleId))
                        {
                            return;
                        }
                        
                        var input = message.Input;
                        
                        if (input.PlayerId != 0 && input.PlayerId != connection.PlayerId)
                            return;

                        input.PlayerId = connection.PlayerId;
                        var battleId = connection.BattleId;
                        var key = (battleId, input.FrameIndex);

                        if (!inputsByFrame.TryGetValue(key, out var frame))
                        {
                            frame = new FrameData
                            {
                                BattleId = battleId.ToString("D"),
                                FrameIndex = input.FrameIndex
                            };
                            inputsByFrame.Add(key, frame);
                        }

                        if (!frame.Inputs.TryAdd(input.PlayerId, input) || frame.Inputs.Count != 2)
                            return;

                        var serverMessage = new BattleServerMessage { Frame = frame };
                        var bytes = new ArraySegment<byte>(serverMessage.ToByteArray());

                        foreach (var entry in joinedBattles)
                        {
                            if (entry.Value.BattleId == battleId && entry.Value.IsReady)
                                server?.Send(entry.Key, bytes, KcpChannel.Reliable);
                        }

                        break;
                    }
                }
            },
            id => { joinedBattles.Remove(id);},
            (id,ErrorCode,message) => Console.WriteLine(message),
            new KcpConfig());
        
        server.Start(7777);
        
        while (!stoppingToken.IsCancellationRequested)
        {
            server.Tick();
            await Task.Delay(10);
        }
        
        server.Stop();
    }
}

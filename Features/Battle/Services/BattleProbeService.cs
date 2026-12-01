using GameVs.Battle.Protocol;
using Google.Protobuf;
using kcp2k;

namespace game_vs_backend.Features.Battle;

public class BattleProbeService : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var joinedBattles = new Dictionary<int, (Guid BattleId, bool IsReady)>();
        var startedBattles = new HashSet<Guid>();
        
        KcpServer? server = null;
        server = new KcpServer(
            id => Console.WriteLine($"客户端已连接:{id}"),
            (id, data, channel) =>
            {
                var message = BattleClientMessage.Parser.ParseFrom(data.Array!, data.Offset, data.Count);

                if (message.PayloadCase == BattleClientMessage.PayloadOneofCase.Join &&
                    Guid.TryParse(message.Join.BattleId, out var battleId) &&
                    battleId != Guid.Empty &&
                    joinedBattles.TryAdd(id, (battleId, false)))
                {
                    Console.WriteLine($"连接 {id} 请求加入对局 {battleId}");
                }

                if (message.PayloadCase == BattleClientMessage.PayloadOneofCase.Ready &&
                    Guid.TryParse(message.Ready.BattleId, out var readyBattleId) &&
                    joinedBattles.TryGetValue(id, out var joined) &&
                    joined.BattleId == readyBattleId &&
                    !joined.IsReady)
                {
                    joinedBattles[id] = (readyBattleId, true);

                    int readyCount = joinedBattles.Values.Count(
                        entry => entry.BattleId == readyBattleId && entry.IsReady);

                    Console.WriteLine($"对局 {readyBattleId} 已就绪 {readyCount}/2");

                    if (readyCount == 2 && startedBattles.Add(readyBattleId))
                    {
                        var start = new BattleStart { BattleId = readyBattleId.ToString("D") };
                        var bytes = new ArraySegment<byte>(start.ToByteArray());

                        foreach (var entry in joinedBattles)
                        {
                            if (entry.Value.BattleId == readyBattleId && entry.Value.IsReady)
                                server?.Send(entry.Key, bytes, KcpChannel.Reliable);
                        }

                        Console.WriteLine($"对局 {readyBattleId} 已向双方发送 BattleStart");
                    }
                }
            },
            id => { joinedBattles.Remove(id); },
            (id,ErrorCode,message) => Console.WriteLine(message),
            new KcpConfig());
        
        server.Start(7777);
        
        Console.WriteLine("KCP 已监听UDP 7777");
        
        while (!stoppingToken.IsCancellationRequested)
        {
            server.Tick();
            await Task.Delay(10);
        }
        
        server.Stop();
    }
}

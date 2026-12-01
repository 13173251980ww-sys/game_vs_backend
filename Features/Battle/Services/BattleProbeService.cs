using GameVs.Battle.Protocol;
using kcp2k;

namespace game_vs_backend.Features.Battle;

public class BattleProbeService : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        KcpServer? server = null;
        server = new KcpServer(
            id => Console.WriteLine($"客户端已连接:{id}"),
            (id, data, channel) =>
            {
                var probe = BattleProbe.Parser.ParseFrom(data.Array!, data.Offset, data.Count);
                Console.WriteLine($"收到帧号 {probe.Frame}，X {probe.MoveX}，Z {probe.MoveZ}");
                server?.Send(id, data, channel);
            },
            id => { },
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
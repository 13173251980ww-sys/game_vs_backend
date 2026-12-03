using GameVs.Battle.Protocol;
using Google.Protobuf;
using kcp2k;

namespace game_vs_backend.Features.Battle;

public class BattleProbeService : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var joinedBattles = new Dictionary<int, (Guid BattleId, bool IsReady, bool IsRoomHost)>();
        var startedBattles = new HashSet<Guid>();
        var inputsByFrame = new Dictionary<(Guid BattleId, uint Frame), Dictionary<bool, BattlePlayerInput>>();
        
        KcpServer? server = null;
        server = new KcpServer(
            id => Console.WriteLine($"客户端已连接:{id}"),
            (id, data, channel) =>
            {
                var message = BattleClientMessage.Parser.ParseFrom(data.Array!, data.Offset, data.Count);
                
                if (message.PayloadCase == BattleClientMessage.PayloadOneofCase.Join &&
                    message.Join.HasIsRoomHost &&
                    Guid.TryParse(message.Join.BattleId, out var battleId) &&
                    battleId != Guid.Empty &&
                    !joinedBattles.Values.Any(entry =>
                        entry.BattleId == battleId && entry.IsRoomHost == message.Join.IsRoomHost) &&
                    joinedBattles.TryAdd(id, (battleId, false, message.Join.IsRoomHost)))
                {
                    string seat = message.Join.IsRoomHost ? "房主" : "客人";
                    Console.WriteLine($"连接 {id} 以{seat}席位加入对局 {battleId}");
                }
                
                if (message.PayloadCase == BattleClientMessage.PayloadOneofCase.Ready &&
                    Guid.TryParse(message.Ready.BattleId, out var readyBattleId) &&
                    joinedBattles.TryGetValue(id, out var joined) &&
                    joined.BattleId == readyBattleId &&
                    !joined.IsReady)
                {
                    joinedBattles[id] = (readyBattleId, true, joined.IsRoomHost);

                    int readyCount = joinedBattles.Values.Count(entry => entry.BattleId == readyBattleId && entry.IsReady);

                    Console.WriteLine($"对局 {readyBattleId} 已就绪 {readyCount}/2");

                    if (readyCount == 2 && startedBattles.Add(readyBattleId))
                    {
                        var start = new BattleStart { BattleId = readyBattleId.ToString("D") };
                        var serverMessage = new BattleServerMessage { Start = start };
                        var bytes = new ArraySegment<byte>(serverMessage.ToByteArray());

                        foreach (var entry in joinedBattles)
                        {
                            if (entry.Value.BattleId == readyBattleId && entry.Value.IsReady)
                                server?.Send(entry.Key, bytes, KcpChannel.Reliable);
                        }

                        Console.WriteLine($"对局 {readyBattleId} 已向双方发送 BattleStart");
                    }
                }
                
                if (message.PayloadCase == BattleClientMessage.PayloadOneofCase.Input &&
                    joinedBattles.TryGetValue(id, out var inputConnection) &&
                    inputConnection.IsReady &&
                    startedBattles.Contains(inputConnection.BattleId))
                {
                    var input = message.Input;
                    var key = (inputConnection.BattleId, input.TargetFrame);
                    
                    if (!inputsByFrame.TryGetValue(key, out var frameInputs))
                    {
                        frameInputs = new Dictionary<bool, BattlePlayerInput>();
                        inputsByFrame.Add(key, frameInputs);
                    }
                    
                    if (frameInputs.TryAdd(inputConnection.IsRoomHost, input) && frameInputs.Count == 2)
                    {
                        var hostInput = frameInputs[true];
                        var guestInput = frameInputs[false];
                        
                        var frame = new BattleFrame
                        {
                            BattleId = key.BattleId.ToString("D"),
                            Frame = input.TargetFrame,
                            HostMoveX = hostInput.MoveX,
                            HostMoveZ = hostInput.MoveZ,
                            GuestMoveX = guestInput.MoveX,
                            GuestMoveZ = guestInput.MoveZ,
                            HostDodgePressed = hostInput.DodgePressed,
                            GuestDodgePressed = guestInput.DodgePressed,
                            HostAttackPressed = hostInput.AttackPressed,
                            GuestAttackPressed = guestInput.AttackPressed,
                            HostFireballPressed = hostInput.FireballPressed,
                            HostFireballReleased = hostInput.FireballReleased,
                            GuestFireballPressed = guestInput.FireballPressed,
                            GuestFireballReleased = guestInput.FireballReleased
                        };
                        
                        var serverMessage = new BattleServerMessage { Frame = frame };
                        var bytes = new ArraySegment<byte>(serverMessage.ToByteArray());
                        
                        foreach (var entry in joinedBattles)
                        {
                            if (entry.Value.BattleId == key.BattleId && entry.Value.IsReady)
                                server?.Send(entry.Key, bytes, KcpChannel.Reliable);
                        }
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

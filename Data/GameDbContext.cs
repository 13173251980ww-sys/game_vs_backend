using Microsoft.EntityFrameworkCore;
using game_vs_backend.Features.Auth;
using game_vs_backend.Features.Character;
using game_vs_backend.Features.Friend;
using game_vs_backend.Features.Rooms;

/// <summary>
/// 维护业务实体和数据库映射的 EF Core 上下文。
/// </summary>
public class GameDbContext : DbContext
{
    public GameDbContext(DbContextOptions<GameDbContext> options) : base(options) { }

    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<Room> Rooms => Set<Room>();
    public DbSet<RoomMember> RoomMembers => Set<RoomMember>();
    public DbSet<RoomChatMessage> RoomChatMessages => Set<RoomChatMessage>();
    public DbSet<PlayerCharacter> PlayerCharacters => Set<PlayerCharacter>();
    public DbSet<FriendRequest> FriendRequests => Set<FriendRequest>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(GameDbContext).Assembly);
    }
}

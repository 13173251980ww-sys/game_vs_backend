using Microsoft.EntityFrameworkCore;
using game_vs_backend.Features.Auth;
using game_vs_backend.Features.Character;
using game_vs_backend.Features.Friend;
using game_vs_backend.Features.Rooms;

public class GameDbContext : DbContext
{
    public GameDbContext(DbContextOptions<GameDbContext> options) : base(options) { }
    
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<Room> Rooms => Set<Room>();
    public DbSet<RoomMember> RoomMembers => Set<RoomMember>();
    public DbSet<PlayerCharacter> PlayerCharacters => Set<PlayerCharacter>();
    public DbSet<FriendRequest> FriendRequests => Set<FriendRequest>();
    
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // 账号表配置。
        var account = modelBuilder.Entity<Account>();
        account.Property(a => a.Username).HasMaxLength(8);
        account.HasIndex(a => a.Username).IsUnique();

        // 房间表配置，Id 作为主键，由数据库自增生成。
        var room = modelBuilder.Entity<Room>();
        room.HasKey(r => r.Id);
        room.Property(r => r.Id).ValueGeneratedOnAdd();

        // 房主 ID 关联账号表，存在房间时限制删除房主账号。
        room.HasOne<Account>()
            .WithMany()
            .HasForeignKey(r => r.OwnerId)
            .OnDelete(DeleteBehavior.Restrict);

        // 成员表配置，同一个账号在同一个房间只能有一条记录。
        var member = modelBuilder.Entity<RoomMember>();
        member.HasKey(m => new { m.RoomId, m.AccountId });
        member.Property(m => m.Username).HasMaxLength(8);

        // 一个房间对应多个成员，通过 RoomId 关联。
        // 删除房间时，一并删除该房间的成员记录。
        room.HasMany(r => r.Members)
            .WithOne()
            .HasForeignKey(m => m.RoomId)
            .OnDelete(DeleteBehavior.Cascade);

        // 成员账号 ID 关联账号表。
        member.HasOne<Account>()
            .WithMany()
            .HasForeignKey(m => m.AccountId)
            .OnDelete(DeleteBehavior.Restrict);
        
        var playerCharacter = modelBuilder.Entity<PlayerCharacter>();

        playerCharacter.ToTable("Characters");
        
        //同一账号可以拥有多个角色，同一角色也可以被多个账号拥有
        playerCharacter.HasKey(x => new { x.AccountId, x.CharacterId });

        //每条拥有记录都属于一个有效的账号
        playerCharacter.HasOne<Account>()
            .WithMany()
            .HasForeignKey(x => x.AccountId)
            .OnDelete(DeleteBehavior.Cascade);
        
        playerCharacter.Property(x => x.Quantity)
            .HasDefaultValue(1);
        
        var friendRequest = modelBuilder.Entity<FriendRequest>();

        friendRequest.HasKey(request => request.Id);

        //发送者和接收者都必须是存在的账号
        friendRequest.HasOne<Account>()
            .WithMany()
            .HasForeignKey(request => request.SenderId)
            .OnDelete(DeleteBehavior.Restrict);

        friendRequest.HasOne<Account>()
            .WithMany()
            .HasForeignKey(request => request.ReceiverId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
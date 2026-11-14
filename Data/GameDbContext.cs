using Microsoft.EntityFrameworkCore;
using game_vs_backend.Features.Auth;

public class GameDbContext : DbContext
{
    public GameDbContext(DbContextOptions<GameDbContext> options) : base(options) { }
    
    public DbSet<Account> Accounts => Set<Account>();
    
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        var account = modelBuilder.Entity<Account>();

        account.Property(a => a.Username).HasMaxLength(8);
        account.HasIndex(a => a.Username).IsUnique();
    }
    
    
}
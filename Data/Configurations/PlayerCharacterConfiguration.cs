using game_vs_backend.Features.Auth;
using game_vs_backend.Features.Character;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace game_vs_backend.Data.Configurations;

public class PlayerCharacterConfiguration : IEntityTypeConfiguration<PlayerCharacter>
{
    public void Configure(EntityTypeBuilder<PlayerCharacter> builder)
    {
        builder.ToTable("Characters");
        
        builder.HasKey(x => new { x.AccountId, x.CharacterId });

        builder.HasOne<Account>()
            .WithMany()
            .HasForeignKey(x => x.AccountId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Property(x => x.Quantity).HasDefaultValue(1);
    }
}

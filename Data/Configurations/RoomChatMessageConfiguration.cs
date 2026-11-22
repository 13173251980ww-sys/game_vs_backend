using game_vs_backend.Features.Rooms;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace game_vs_backend.Data.Configurations;

public class RoomChatMessageConfiguration : IEntityTypeConfiguration<RoomChatMessage>
{
    public void Configure(EntityTypeBuilder<RoomChatMessage> builder)
    {
        builder.ToTable("roomchatmessages");

        builder.HasKey(message => message.Id);

        builder.Property(message => message.Id)
            .ValueGeneratedOnAdd();

        builder.Property(message => message.SenderUsername)
            .HasMaxLength(8)
            .IsRequired();

        builder.Property(message => message.Content)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(message => message.SentAtUtc)
            .IsRequired();

        // 按房间查询，并按消息 ID 分页。
        builder.HasIndex(message => new
        {
            message.RoomId,
            message.Id
        });
    }
}

using Application.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations;

public class BotUserConfiguration : IEntityTypeConfiguration<BotUser>
{
    public void Configure(EntityTypeBuilder<BotUser> builder)
    {
        builder.ToTable("users");
        builder.HasKey(x => x.UserId);
        builder.Property(x => x.UserId)
            .HasColumnName("user_id")
            .ValueGeneratedNever()
            .IsRequired();
        builder.Property(x => x.ChatId)
            .HasColumnName("chat_id")
            .IsRequired();
        builder.Property(x => x.NotifyEnabled)
            .HasColumnName("notify_enabled")
            .IsRequired();
        builder.Property(x => x.LastNotifiedDate)
            .HasColumnName("last_notified_date")
            .IsRequired(false);
    }
}
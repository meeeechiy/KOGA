using Infrastructure.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations;

public sealed class AnalyticsEventConfiguration : IEntityTypeConfiguration<AnalyticsEvent>
{
    public void Configure(EntityTypeBuilder<AnalyticsEvent> builder)
    {
        builder.ToTable("analytics_events");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id)
            .HasColumnName("id")
            .ValueGeneratedOnAdd();
        builder.Property(e => e.UserId)
            .HasColumnName("user_id")
            .IsRequired();
        builder.Property(e => e.EventType)
            .HasColumnName("event_type")
            .HasConversion<string>()
            .IsRequired();
        builder.Property(e => e.EntityId)
            .HasColumnName("entity_id")
            .IsRequired(false);
        builder.Property(e => e.Source)
            .HasColumnName("source")
            .IsRequired(false);
        builder.Property(e => e.CreatedAtUtc)
            .HasColumnName("created_at")
            .IsRequired();

        builder.HasIndex(e => new { e.EventType, e.CreatedAtUtc })
            .HasDatabaseName("idx_analytics_type_created");
        builder.HasIndex(e => new { e.UserId, e.CreatedAtUtc })
            .HasDatabaseName("idx_analytics_user_created");
    }
}

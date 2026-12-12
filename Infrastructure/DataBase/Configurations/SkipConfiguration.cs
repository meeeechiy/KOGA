using Domain.Entities;
using Infrastructure.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations;

public class SkipConfiguration: IEntityTypeConfiguration<Skip>
{
    public void Configure(EntityTypeBuilder<Skip> builder)
    {
        builder.ToTable("skips");
        builder.HasKey(s => new { s.UserId, s.EventId });
        builder.HasOne<Event>()
            .WithMany()
            .HasForeignKey(s => s.EventId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Property(e => e.UserId)
            .HasColumnName("user_id")
            .IsRequired();
        builder.Property(e => e.EventId)
            .HasColumnName("event_id")
            .IsRequired();
    }
}
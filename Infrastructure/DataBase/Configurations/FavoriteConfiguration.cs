using Domain.Entities;
using Infrastructure.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations;

public class FavoriteConfiguration : IEntityTypeConfiguration<Favorite>
{
    public void Configure(EntityTypeBuilder<Favorite > builder)
    {
        builder.ToTable("favorites");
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
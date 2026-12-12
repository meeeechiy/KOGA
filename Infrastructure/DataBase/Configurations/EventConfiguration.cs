using Domain.Entities;
using Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations;

public class EventConfiguration : IEntityTypeConfiguration<Event>
{
    public void Configure(EntityTypeBuilder<Event> builder)
    {
        builder.ToTable("events");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id)
            .HasColumnName("id")
            .ValueGeneratedOnAdd();
        builder.Property(e => e.OwnerId)
            .HasColumnName("owner_id")
            .IsRequired();
        builder.Property(e => e.Title)
            .HasColumnName("title")
            .HasConversion(title => title.Value, value => EventTitle.Create(value).Value)
            .IsRequired();
        builder.Property(e => e.Category)
            .HasColumnName("category")
            .HasConversion(category => category.Name, value => Category.FromName(value).Value)
            .IsRequired();
        builder.Property(e => e.Description)
            .HasColumnName("description")
            .HasConversion(description => description.Value, value => EventDescription.Create(value).Value)
            .IsRequired();
        builder.Property(e => e.Date)
            .HasColumnName("event_date")
            .HasConversion(date => date!.Value, value => EventDate.Restore(value))
            .IsRequired(false);
        builder.Property(e => e.PeopleCount)
            .HasColumnName("people")
            .HasConversion(count => count.Value, value => PeopleCount.Create(value.ToString()).Value)
            .IsRequired();
        builder.Property(e => e.PhotoFileId)
            .HasColumnName("photo")
            .IsRequired(false);
        builder.Property(e => e.GroupLink)
            .HasColumnName("grp")
            .HasConversion(
                link => link == null ? null : link.Value,
                value => string.IsNullOrWhiteSpace(value) ? null : GroupLink.Create(value).Value)
            .IsRequired(false);
    }
}
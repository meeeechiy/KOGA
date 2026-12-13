using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Infrastructure.Configurations;
using Infrastructure.Models;

namespace Infrastructure;

public class KogaDbContext : DbContext
{
    public DbSet<Event> Events =>  Set<Event>();
    public DbSet<Skip> Skips =>  Set<Skip>();
    public DbSet<Favorite> Favorites =>  Set<Favorite>();
    public DbSet<BotUser> Users => Set<BotUser>();
    public DbSet<AnalyticsEvent> AnalyticsEvents => Set<AnalyticsEvent>();
    public KogaDbContext(DbContextOptions<KogaDbContext> options) : base(options)
    {
    }
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfiguration(new EventConfiguration());
        modelBuilder.ApplyConfiguration(new SkipConfiguration());
        modelBuilder.ApplyConfiguration(new FavoriteConfiguration());
        modelBuilder.ApplyConfiguration(new BotUserConfiguration());
        modelBuilder.ApplyConfiguration(new AnalyticsEventConfiguration());
    }
}
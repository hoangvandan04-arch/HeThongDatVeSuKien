using Event.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace Event.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

public DbSet<Event.Api.Entities.Event> Events
    => Set<Event.Api.Entities.Event>();

    public DbSet<Booking> Bookings => Set<Booking>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Event.Api.Entities.Event>(entity =>
        {
            entity.Property(e => e.Name)
                .IsRequired()
                .HasMaxLength(200);

            entity.Property(e => e.Price)
                .HasColumnType("decimal(18,2)");
        });

        modelBuilder.Entity<Booking>(entity =>
        {
            entity.Property(b => b.UserId)
                .IsRequired()
                .HasMaxLength(100);

            entity.Property(b => b.Status)
                .IsRequired()
                .HasMaxLength(30);

            entity.HasOne(b => b.Event)
                .WithMany(e => e.Bookings)
                .HasForeignKey(b => b.EventId);
        });
    }
}
using Microsoft.EntityFrameworkCore;
using RoomBooking.Api.Entities;

namespace RoomBooking.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public const int MaxTextLength = 100;

    public DbSet<Room> Rooms => Set<Room>();
    public DbSet<Booking> Bookings => Set<Booking>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Room>(room =>
        {
            room.Property(r => r.Name).HasMaxLength(MaxTextLength);
            room.HasData(SeedRooms);
        });

        modelBuilder.Entity<Booking>(booking =>
        {
            booking.Property(b => b.Title).HasMaxLength(MaxTextLength);
            booking.Property(b => b.BookedBy).HasMaxLength(MaxTextLength);

            booking.HasOne(b => b.Room)
                .WithMany(r => r.Bookings)
                .HasForeignKey(b => b.RoomId)
                .OnDelete(DeleteBehavior.Cascade);

            // Every schedule and overlap query filters by room and time.
            booking.HasIndex(b => new { b.RoomId, b.StartTime });
        });
    }

    private static readonly Room[] SeedRooms =
    [
        new() { Id = 1, Name = "Focus Room", Capacity = 4, Floor = 1 },
        new() { Id = 2, Name = "Huddle Room", Capacity = 6, Floor = 1 },
        new() { Id = 3, Name = "Meeting Room", Capacity = 8, Floor = 2 },
        new() { Id = 4, Name = "Conference Room", Capacity = 12, Floor = 2 },
        new() { Id = 5, Name = "Boardroom", Capacity = 20, Floor = 3 },
    ];
}

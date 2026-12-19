using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;
using RoomBooking.Api.Data;
using RoomBooking.Api.Dtos;
using RoomBooking.Api.Errors;
using RoomBooking.Api.Services;

namespace RoomBooking.Tests;

public sealed class RoomServiceTests : IDisposable
{
    // Seeded rooms: 1 Focus Room (4), 2 Huddle Room (6), 3 Meeting Room (8), 4 Conference Room (12), 5 Boardroom (20).
    private static readonly DateOnly Day = new(2030, 1, 7);

    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private readonly AppDbContext _db;
    private readonly RoomService _rooms;
    private readonly BookingService _bookings;

    public RoomServiceTests()
    {
        var clock = new FakeTimeProvider(new DateTimeOffset(At("07:00"), TimeSpan.Zero));
        _connection.Open();
        _db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options);
        _db.Database.EnsureCreated();
        _rooms = new RoomService(_db, clock);
        _bookings = new BookingService(_db, clock);
    }

    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();
    }

    private static DateTime At(string time) => Day.ToDateTime(TimeOnly.Parse(time));

    private Task Book(int roomId, string start, string end) =>
        _bookings.CreateAsync(
            new CreateBookingRequest
            {
                RoomId = roomId,
                Title = "Workshop",
                BookedBy = "menna",
                StartTime = At(start),
                EndTime = At(end),
            },
            CancellationToken.None);

    private async Task<int[]> AvailableRoomIds(string start, string end, int minCapacity = 1)
    {
        var rooms = await _rooms.GetAvailableAsync(At(start), At(end), minCapacity, CancellationToken.None);
        return rooms.Select(r => r.Id).ToArray();
    }

    [Fact]
    public async Task GetAll_returns_the_seeded_rooms()
    {
        var rooms = await _rooms.GetAllAsync(CancellationToken.None);

        Assert.Equal(5, rooms.Count);
    }

    [Fact]
    public async Task GetAvailable_returns_every_room_smallest_first_when_nothing_is_booked()
    {
        var available = await AvailableRoomIds("10:00", "11:00");

        Assert.Equal([1, 2, 3, 4, 5], available);
    }

    [Fact]
    public async Task GetAvailable_excludes_rooms_with_an_overlapping_booking()
    {
        await Book(roomId: 2, "10:30", "11:30");

        var available = await AvailableRoomIds("10:00", "11:00");

        Assert.Equal([1, 3, 4, 5], available);
    }

    [Fact]
    public async Task GetAvailable_keeps_rooms_whose_bookings_are_back_to_back_with_the_slot()
    {
        await Book(roomId: 2, "09:00", "10:00");
        await Book(roomId: 2, "11:00", "12:00");

        Assert.Contains(2, await AvailableRoomIds("10:00", "11:00"));
    }

    [Fact]
    public async Task GetAvailable_filters_by_minimum_capacity()
    {
        var available = await AvailableRoomIds("10:00", "11:00", minCapacity: 8);

        Assert.Equal([3, 4, 5], available);
    }

    [Fact]
    public async Task GetAvailable_applies_the_slot_rules()
    {
        var exception = await Assert.ThrowsAsync<BookingValidationException>(
            () => AvailableRoomIds("19:00", "21:00"));

        Assert.Equal(BookingErrors.OutsideWorkingHours, exception.Message);
    }
}

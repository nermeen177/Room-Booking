using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;
using RoomBooking.Api.Data;
using RoomBooking.Api.Dtos;
using RoomBooking.Api.Errors;
using RoomBooking.Api.Services;

namespace RoomBooking.Tests;

/// <summary>
/// Runs the service against a real (in-memory) SQLite database so the overlap query is tested
/// as the SQL that EF Core actually generates.
/// </summary>
public sealed class BookingServiceTests : IDisposable
{
    private const int RoomId = 1;
    private const int OtherRoomId = 2;
    private const int UnknownRoomId = 999;

    private static readonly DateOnly Day = new(2030, 1, 7);

    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private readonly AppDbContext _db;
    private readonly FakeTimeProvider _clock = new(At("07:00"));
    private readonly BookingService _service;

    public BookingServiceTests()
    {
        _connection.Open();
        _db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options);
        _db.Database.EnsureCreated();
        _service = new BookingService(_db, _clock);
    }

    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();
    }

    // FakeTimeProvider's local time zone is UTC, so this is also the local wall-clock time.
    private static DateTimeOffset At(string time) =>
        new(Day.ToDateTime(TimeOnly.Parse(time)), TimeSpan.Zero);

    private static CreateBookingRequest Request(string start, string end, int roomId = RoomId) => new()
    {
        RoomId = roomId,
        Title = "Sprint planning",
        BookedBy = "menna",
        StartTime = Day.ToDateTime(TimeOnly.Parse(start)),
        EndTime = Day.ToDateTime(TimeOnly.Parse(end)),
    };

    private Task<BookingResponse> Book(string start, string end, int roomId = RoomId) =>
        _service.CreateAsync(Request(start, end, roomId), CancellationToken.None);

    [Fact]
    public async Task Create_saves_the_booking_and_sets_CreatedAt_from_the_clock()
    {
        var booking = await Book("10:00", "11:00");

        Assert.True(booking.Id > 0);
        Assert.Equal(Day.ToDateTime(new TimeOnly(10, 0)), booking.StartTime);
        Assert.Equal(Day.ToDateTime(new TimeOnly(7, 0)), booking.CreatedAt);
    }

    [Theory]
    [InlineData("10:00", "11:00")] // identical slot
    [InlineData("09:30", "10:30")] // overlaps the start
    [InlineData("10:30", "11:30")] // overlaps the end
    [InlineData("10:15", "10:45")] // inside the existing booking
    [InlineData("09:00", "12:00")] // encloses the existing booking
    [InlineData("10:59", "11:30")] // overlaps by a single minute
    public async Task Create_rejects_a_slot_that_overlaps_an_existing_booking(string start, string end)
    {
        await Book("10:00", "11:00");

        var exception = await Assert.ThrowsAsync<BookingConflictException>(() => Book(start, end));

        Assert.Equal("The room is already booked from 10:00 to 11:00.", exception.Message);
    }

    [Theory]
    [InlineData("09:00", "10:00")] // ends when the existing booking starts
    [InlineData("11:00", "12:00")] // starts when the existing booking ends
    public async Task Create_allows_back_to_back_bookings(string start, string end)
    {
        await Book("10:00", "11:00");

        var booking = await Book(start, end);

        Assert.True(booking.Id > 0);
    }

    [Fact]
    public async Task Create_allows_the_same_slot_in_a_different_room()
    {
        await Book("10:00", "11:00");

        var booking = await Book("10:00", "11:00", OtherRoomId);

        Assert.Equal(OtherRoomId, booking.RoomId);
    }

    [Fact]
    public async Task Create_rejects_an_unknown_room()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => Book("10:00", "11:00", UnknownRoomId));
    }

    [Fact]
    public async Task Create_applies_the_slot_rules()
    {
        var exception = await Assert.ThrowsAsync<BookingValidationException>(() => Book("06:00", "07:30"));

        Assert.Equal(BookingErrors.StartsInPast, exception.Message);
    }

    [Fact]
    public async Task Create_ignores_seconds_so_back_to_back_still_works()
    {
        await Book("10:00", "11:00");
        var request = Request("11:00", "12:00") with
        {
            StartTime = Day.ToDateTime(new TimeOnly(11, 0, 45)),
        };

        var booking = await _service.CreateAsync(request, CancellationToken.None);

        Assert.Equal(Day.ToDateTime(new TimeOnly(11, 0)), booking.StartTime);
    }

    [Fact]
    public async Task Cancel_frees_the_slot_for_a_new_booking()
    {
        var booking = await Book("10:00", "11:00");

        await _service.CancelAsync(booking.Id, CancellationToken.None);
        var rebooked = await Book("10:00", "11:00");

        Assert.NotEqual(booking.Id, rebooked.Id);
    }

    [Theory]
    [InlineData("10:00")] // exactly at the start time
    [InlineData("10:30")] // in progress
    [InlineData("12:00")] // finished
    public async Task Cancel_rejects_a_booking_that_has_started(string currentTime)
    {
        var booking = await Book("10:00", "11:00");
        _clock.SetUtcNow(At(currentTime));

        var exception = await Assert.ThrowsAsync<BookingValidationException>(
            () => _service.CancelAsync(booking.Id, CancellationToken.None));

        Assert.Equal(BookingErrors.AlreadyStarted, exception.Message);
    }

    [Fact]
    public async Task Cancel_rejects_an_unknown_booking()
    {
        await Assert.ThrowsAsync<NotFoundException>(
            () => _service.CancelAsync(bookingId: 12345, CancellationToken.None));
    }

    [Fact]
    public async Task GetForRoomOnDate_returns_only_that_rooms_day_ordered_by_start_time()
    {
        await Book("14:00", "15:00");
        await Book("09:00", "10:00");
        await Book("11:00", "12:00");
        await Book("09:00", "10:00", OtherRoomId);
        await _service.CreateAsync(
            Request("09:00", "10:00") with
            {
                StartTime = Day.AddDays(1).ToDateTime(new TimeOnly(9, 0)),
                EndTime = Day.AddDays(1).ToDateTime(new TimeOnly(10, 0)),
            },
            CancellationToken.None);

        var bookings = await _service.GetForRoomOnDateAsync(RoomId, Day, CancellationToken.None);

        Assert.Equal(
            ["09:00", "11:00", "14:00"],
            bookings.Select(b => b.StartTime.ToString("HH:mm")));
        Assert.All(bookings, b => Assert.Equal(RoomId, b.RoomId));
    }

    [Fact]
    public async Task GetForRoomOnDate_rejects_an_unknown_room()
    {
        await Assert.ThrowsAsync<NotFoundException>(
            () => _service.GetForRoomOnDateAsync(UnknownRoomId, Day, CancellationToken.None));
    }
}

using Microsoft.EntityFrameworkCore;
using RoomBooking.Api.Data;
using RoomBooking.Api.Dtos;
using RoomBooking.Api.Entities;
using RoomBooking.Api.Errors;

namespace RoomBooking.Api.Services;

public class BookingService(AppDbContext db, TimeProvider timeProvider) : IBookingService
{
    /// <summary>Current office-local wall-clock time, matching how booking times are stored.</summary>
    private DateTime Now => timeProvider.GetLocalNow().DateTime;

    public async Task<IReadOnlyList<BookingResponse>> GetForRoomOnDateAsync(
        int roomId, DateOnly date, CancellationToken cancellationToken)
    {
        await EnsureRoomExistsAsync(roomId, cancellationToken);

        // A half-open range keeps the query on the (RoomId, StartTime) index.
        var dayStart = date.ToDateTime(TimeOnly.MinValue);
        var nextDayStart = dayStart.AddDays(1);

        var bookings = await db.Bookings
            .AsNoTracking()
            .Where(b => b.RoomId == roomId && b.StartTime >= dayStart && b.StartTime < nextDayStart)
            .OrderBy(b => b.StartTime)
            .ToListAsync(cancellationToken);

        return bookings.Select(b => b.ToResponse()).ToList();
    }

    public async Task<BookingResponse> CreateAsync(
        CreateBookingRequest request, CancellationToken cancellationToken)
    {
        var roomId = request.RoomId!.Value;
        await EnsureRoomExistsAsync(roomId, cancellationToken);

        var booking = new Booking
        {
            RoomId = roomId,
            Title = request.Title.Trim(),
            BookedBy = request.BookedBy.Trim(),
            StartTime = request.StartTime!.Value,
            EndTime = request.EndTime!.Value,
            CreatedAt = Now,
        };

        db.Bookings.Add(booking);
        await db.SaveChangesAsync(cancellationToken);

        return booking.ToResponse();
    }

    public async Task CancelAsync(int bookingId, CancellationToken cancellationToken)
    {
        var booking = await db.Bookings.FindAsync([bookingId], cancellationToken)
            ?? throw new NotFoundException($"Booking {bookingId} was not found.");

        db.Bookings.Remove(booking);
        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task EnsureRoomExistsAsync(int roomId, CancellationToken cancellationToken)
    {
        var roomExists = await db.Rooms.AnyAsync(r => r.Id == roomId, cancellationToken);
        if (!roomExists)
        {
            throw new NotFoundException($"Room {roomId} was not found.");
        }
    }
}

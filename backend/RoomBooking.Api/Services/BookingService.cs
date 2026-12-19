using Microsoft.EntityFrameworkCore;
using RoomBooking.Api.Data;
using RoomBooking.Api.Dtos;
using RoomBooking.Api.Entities;
using RoomBooking.Api.Errors;

namespace RoomBooking.Api.Services;

public class BookingService(AppDbContext db, TimeProvider timeProvider) : IBookingService
{
    // Serialises "check for overlap, then insert" so two simultaneous requests for the same slot
    // can't both pass the check. Enough for a single API instance; see the README for scaling out.
    private static readonly SemaphoreSlim CreateLock = new(1, 1);

    /// <summary>
    /// Current office-local wall-clock time in whole minutes, matching how booking times are stored.
    /// </summary>
    private DateTime Now => BookingRules.TruncateToMinute(timeProvider.GetLocalNow().DateTime);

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
        var start = BookingRules.TruncateToMinute(request.StartTime!.Value);
        var end = BookingRules.TruncateToMinute(request.EndTime!.Value);

        BookingRules.ValidateSlot(start, end, Now);
        await EnsureRoomExistsAsync(roomId, cancellationToken);

        var booking = new Booking
        {
            RoomId = roomId,
            Title = request.Title.Trim(),
            BookedBy = request.BookedBy.Trim(),
            StartTime = start,
            EndTime = end,
            CreatedAt = Now,
        };

        await CreateLock.WaitAsync(cancellationToken);
        try
        {
            await EnsureSlotIsFreeAsync(roomId, start, end, cancellationToken);

            db.Bookings.Add(booking);
            await db.SaveChangesAsync(cancellationToken);
        }
        finally
        {
            CreateLock.Release();
        }

        return booking.ToResponse();
    }

    public async Task CancelAsync(int bookingId, CancellationToken cancellationToken)
    {
        var booking = await db.Bookings.FindAsync([bookingId], cancellationToken)
            ?? throw new NotFoundException($"Booking {bookingId} was not found.");

        // Started and finished bookings are kept as a record of how the room was used.
        if (booking.StartTime <= Now)
        {
            throw new BookingValidationException(BookingErrors.AlreadyStarted);
        }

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

    private async Task EnsureSlotIsFreeAsync(
        int roomId, DateTime start, DateTime end, CancellationToken cancellationToken)
    {
        var clash = await db.Bookings
            .AsNoTracking()
            .Where(b => b.RoomId == roomId)
            .Where(BookingRules.OverlapsWith(start, end))
            .OrderBy(b => b.StartTime)
            .FirstOrDefaultAsync(cancellationToken);

        if (clash is not null)
        {
            throw new BookingConflictException(BookingErrors.Conflict(clash.StartTime, clash.EndTime));
        }
    }
}

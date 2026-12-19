using Microsoft.EntityFrameworkCore;
using RoomBooking.Api.Data;
using RoomBooking.Api.Dtos;

namespace RoomBooking.Api.Services;

public class RoomService(AppDbContext db, TimeProvider timeProvider) : IRoomService
{
    public async Task<IReadOnlyList<RoomResponse>> GetAllAsync(CancellationToken cancellationToken)
    {
        var rooms = await db.Rooms
            .AsNoTracking()
            .OrderBy(r => r.Floor)
            .ThenBy(r => r.Name)
            .ToListAsync(cancellationToken);

        return rooms.Select(r => r.ToResponse()).ToList();
    }

    public async Task<IReadOnlyList<RoomResponse>> GetAvailableAsync(
        DateTime start, DateTime end, int minCapacity, CancellationToken cancellationToken)
    {
        start = BookingRules.TruncateToMinute(start);
        end = BookingRules.TruncateToMinute(end);

        // Only offer slots that could actually be booked.
        BookingRules.ValidateSlot(start, end, timeProvider.GetOfficeNow());

        var busyRoomIds = db.Bookings
            .Where(BookingRules.OverlapsWith(start, end))
            .Select(b => b.RoomId);

        var rooms = await db.Rooms
            .AsNoTracking()
            .Where(r => r.Capacity >= minCapacity && !busyRoomIds.Contains(r.Id))
            .OrderBy(r => r.Capacity)
            .ThenBy(r => r.Name)
            .ToListAsync(cancellationToken);

        return rooms.Select(r => r.ToResponse()).ToList();
    }
}

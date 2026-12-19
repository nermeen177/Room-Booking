using RoomBooking.Api.Dtos;

namespace RoomBooking.Api.Services;

public interface IRoomService
{
    Task<IReadOnlyList<RoomResponse>> GetAllAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Rooms with at least <paramref name="minCapacity"/> seats and no booking overlapping the slot,
    /// smallest suitable room first. The slot must satisfy the same rules as a new booking.
    /// </summary>
    Task<IReadOnlyList<RoomResponse>> GetAvailableAsync(
        DateTime start, DateTime end, int minCapacity, CancellationToken cancellationToken);
}

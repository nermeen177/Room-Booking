using RoomBooking.Api.Dtos;

namespace RoomBooking.Api.Services;

public interface IBookingService
{
    /// <summary>Bookings that start on <paramref name="date"/> in the room, ordered by start time.</summary>
    Task<IReadOnlyList<BookingResponse>> GetForRoomOnDateAsync(
        int roomId, DateOnly date, CancellationToken cancellationToken);

    Task<BookingResponse> CreateAsync(CreateBookingRequest request, CancellationToken cancellationToken);

    Task CancelAsync(int bookingId, CancellationToken cancellationToken);
}

using RoomBooking.Api.Entities;

namespace RoomBooking.Api.Dtos;

public static class MappingExtensions
{
    public static RoomResponse ToResponse(this Room room) =>
        new(room.Id, room.Name, room.Capacity, room.Floor);

    public static BookingResponse ToResponse(this Booking booking) =>
        new(booking.Id,
            booking.RoomId,
            booking.Title,
            booking.BookedBy,
            booking.StartTime,
            booking.EndTime,
            booking.CreatedAt);
}

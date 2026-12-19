namespace RoomBooking.Api.Dtos;

public record BookingResponse(
    int Id,
    int RoomId,
    string Title,
    string BookedBy,
    DateTime StartTime,
    DateTime EndTime,
    DateTime CreatedAt);

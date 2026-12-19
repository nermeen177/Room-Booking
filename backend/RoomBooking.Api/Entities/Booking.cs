namespace RoomBooking.Api.Entities;

/// <summary>
/// A reservation of a room. All times are office-local wall-clock times (no time zone).
/// </summary>
public class Booking
{
    public int Id { get; set; }
    public int RoomId { get; set; }
    public Room? Room { get; set; }
    public required string Title { get; set; }
    public required string BookedBy { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public DateTime CreatedAt { get; set; }
}

namespace RoomBooking.Api.Entities;

public class Room
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public int Capacity { get; set; }
    public int Floor { get; set; }

    public ICollection<Booking> Bookings { get; } = new List<Booking>();
}

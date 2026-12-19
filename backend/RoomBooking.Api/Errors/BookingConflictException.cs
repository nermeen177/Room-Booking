namespace RoomBooking.Api.Errors;

/// <summary>The requested slot overlaps an existing booking in the same room (HTTP 409).</summary>
public class BookingConflictException(string message) : Exception(message);

namespace RoomBooking.Api.Errors;

/// <summary>The request breaks a booking rule (HTTP 400).</summary>
public class BookingValidationException(string message) : Exception(message);

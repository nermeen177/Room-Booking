namespace RoomBooking.Api.Errors;

/// <summary>The requested room or booking does not exist (HTTP 404).</summary>
public class NotFoundException(string message) : Exception(message);

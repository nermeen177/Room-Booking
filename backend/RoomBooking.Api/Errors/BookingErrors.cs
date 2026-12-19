namespace RoomBooking.Api.Errors;

/// <summary>User-facing messages for broken booking rules, kept in one place.</summary>
public static class BookingErrors
{
    public const string EndNotAfterStart = "The end time must be after the start time.";
    public const string StartsInPast = "A booking can't be made in the past.";
    public const string NotSameDay = "A booking must start and end on the same day.";
    public const string OutsideWorkingHours = "Bookings must fall within working hours, 08:00 to 20:00.";
    public const string TooLong = "A booking can't be longer than 4 hours.";
    public const string AlreadyStarted = "A booking that has already started can't be cancelled.";

    public static string Conflict(DateTime existingStart, DateTime existingEnd) =>
        $"The room is already booked from {existingStart:HH:mm} to {existingEnd:HH:mm}.";
}

namespace RoomBooking.Api.Services;

public static class TimeProviderExtensions
{
    /// <summary>
    /// Current office-local wall-clock time in whole minutes, matching how booking times are stored.
    /// </summary>
    public static DateTime GetOfficeNow(this TimeProvider timeProvider) =>
        BookingRules.TruncateToMinute(timeProvider.GetLocalNow().DateTime);
}

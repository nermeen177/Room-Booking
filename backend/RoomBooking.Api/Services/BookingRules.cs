using System.Linq.Expressions;
using RoomBooking.Api.Entities;
using RoomBooking.Api.Errors;

namespace RoomBooking.Api.Services;

/// <summary>
/// The booking rules, free of any database or HTTP concern so they can be unit-tested directly.
/// All times are office-local wall-clock times.
/// </summary>
public static class BookingRules
{
    public static readonly TimeSpan OpeningTime = TimeSpan.FromHours(8);
    public static readonly TimeSpan ClosingTime = TimeSpan.FromHours(20);
    public static readonly TimeSpan MaxDuration = TimeSpan.FromHours(4);

    /// <summary>
    /// Checks the rules that depend only on the requested slot and the current time.
    /// Boundaries are inclusive: 08:00 start, 20:00 end and exactly 4 hours are all valid.
    /// </summary>
    /// <exception cref="BookingValidationException">The first rule that is broken.</exception>
    public static void ValidateSlot(DateTime start, DateTime end, DateTime now)
    {
        if (end <= start)
        {
            throw new BookingValidationException(BookingErrors.EndNotAfterStart);
        }

        if (start < now)
        {
            throw new BookingValidationException(BookingErrors.StartsInPast);
        }

        if (start.Date != end.Date)
        {
            throw new BookingValidationException(BookingErrors.NotSameDay);
        }

        if (start.TimeOfDay < OpeningTime || end.TimeOfDay > ClosingTime)
        {
            throw new BookingValidationException(BookingErrors.OutsideWorkingHours);
        }

        if (end - start > MaxDuration)
        {
            throw new BookingValidationException(BookingErrors.TooLong);
        }
    }

    /// <summary>
    /// Matches bookings that overlap the given slot: two slots overlap when each starts before the
    /// other ends. The strict comparisons are what allow back-to-back bookings (one ends at 10:00,
    /// the next starts at 10:00). Returned as an expression so EF Core can translate it to SQL.
    /// </summary>
    public static Expression<Func<Booking, bool>> OverlapsWith(DateTime start, DateTime end) =>
        booking => booking.StartTime < end && booking.EndTime > start;

    /// <summary>Bookings work in whole minutes; seconds and smaller are dropped.</summary>
    public static DateTime TruncateToMinute(DateTime value) =>
        new(value.Year, value.Month, value.Day, value.Hour, value.Minute, 0, DateTimeKind.Unspecified);
}

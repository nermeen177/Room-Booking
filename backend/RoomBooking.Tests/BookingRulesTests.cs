using RoomBooking.Api.Errors;
using RoomBooking.Api.Services;

namespace RoomBooking.Tests;

public class BookingRulesTests
{
    // "Now" is early on a Monday, so every slot later that day is in the future.
    private static readonly DateTime Now = new(2030, 1, 7, 7, 0, 0);

    private static DateTime At(string time, int dayOffset = 0) =>
        Now.Date.AddDays(dayOffset) + TimeSpan.Parse(time);

    [Theory]
    [InlineData("08:00", "09:00")] // starts exactly at opening
    [InlineData("19:00", "20:00")] // ends exactly at closing
    [InlineData("10:00", "14:00")] // exactly the maximum duration
    [InlineData("10:00", "10:01")] // shortest possible booking
    public void ValidateSlot_accepts_slots_on_the_boundaries(string start, string end)
    {
        var exception = Record.Exception(() => BookingRules.ValidateSlot(At(start), At(end), Now));

        Assert.Null(exception);
    }

    [Theory]
    [InlineData("10:00", "10:00")]
    [InlineData("11:00", "10:00")]
    public void ValidateSlot_rejects_end_not_after_start(string start, string end)
    {
        AssertRejected(At(start), At(end), Now, BookingErrors.EndNotAfterStart);
    }

    [Fact]
    public void ValidateSlot_rejects_a_start_in_the_past()
    {
        var now = At("10:01");

        AssertRejected(At("10:00"), At("11:00"), now, BookingErrors.StartsInPast);
    }

    [Fact]
    public void ValidateSlot_accepts_a_start_at_the_current_minute()
    {
        var now = At("10:00");

        var exception = Record.Exception(() => BookingRules.ValidateSlot(At("10:00"), At("11:00"), now));

        Assert.Null(exception);
    }

    [Fact]
    public void ValidateSlot_rejects_a_booking_spanning_two_days()
    {
        AssertRejected(At("19:00"), At("09:00", dayOffset: 1), Now, BookingErrors.NotSameDay);
    }

    [Fact]
    public void ValidateSlot_rejects_a_booking_ending_at_midnight()
    {
        AssertRejected(At("21:00"), At("00:00", dayOffset: 1), Now, BookingErrors.NotSameDay);
    }

    [Theory]
    [InlineData("07:59", "09:00")] // starts a minute before opening
    [InlineData("19:00", "20:01")] // ends a minute after closing
    [InlineData("07:00", "07:45")] // entirely before opening
    [InlineData("20:00", "21:00")] // entirely after closing
    public void ValidateSlot_rejects_slots_outside_working_hours(string start, string end)
    {
        AssertRejected(At(start), At(end), Now, BookingErrors.OutsideWorkingHours);
    }

    [Fact]
    public void ValidateSlot_rejects_a_booking_longer_than_four_hours()
    {
        AssertRejected(At("10:00"), At("14:01"), Now, BookingErrors.TooLong);
    }

    [Fact]
    public void TruncateToMinute_drops_seconds_and_milliseconds()
    {
        var value = new DateTime(2030, 1, 7, 10, 30, 59, 999);

        Assert.Equal(new DateTime(2030, 1, 7, 10, 30, 0), BookingRules.TruncateToMinute(value));
    }

    private static void AssertRejected(DateTime start, DateTime end, DateTime now, string expectedMessage)
    {
        var exception = Assert.Throws<BookingValidationException>(
            () => BookingRules.ValidateSlot(start, end, now));

        Assert.Equal(expectedMessage, exception.Message);
    }
}

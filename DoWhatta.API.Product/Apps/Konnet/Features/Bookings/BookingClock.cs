namespace DoWhatta.API.Product.Apps.Konnet.Features.Bookings
{
    /// <summary>
    /// "Today" for a booking's date, in the time zone the product runs in (setting <c>Booking:TimeZone</c>, an IANA or Windows
    /// id such as Asia/Kolkata). A booking carries a calendar date, not an instant, so comparing it with the server's UTC
    /// date would be wrong for several hours a day. With no setting, or one the server does not know, UTC is used.
    /// </summary>
    public static class BookingClock
    {
        public const string Setting = "Booking:TimeZone";

        public static DateTime Today(string? timeZoneId, DateTime? utcNow = null)
        {
            var now = utcNow ?? DateTime.UtcNow;
            if (!string.IsNullOrWhiteSpace(timeZoneId))
            {
                try { return TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(now, DateTimeKind.Utc), TimeZoneInfo.FindSystemTimeZoneById(timeZoneId.Trim())).Date; }
                catch (TimeZoneNotFoundException) { }
                catch (InvalidTimeZoneException) { }
            }
            return now.Date;
        }

        /// <summary>The time of day now in the product's time zone (UTC when none is set), to compare with a task's start time.</summary>
        public static TimeSpan TimeOfDay(string? timeZoneId, DateTime? utcNow = null)
        {
            var now = DateTime.SpecifyKind(utcNow ?? DateTime.UtcNow, DateTimeKind.Utc);
            if (!string.IsNullOrWhiteSpace(timeZoneId))
            {
                try { return TimeZoneInfo.ConvertTimeFromUtc(now, TimeZoneInfo.FindSystemTimeZoneById(timeZoneId.Trim())).TimeOfDay; }
                catch (TimeZoneNotFoundException) { }
                catch (InvalidTimeZoneException) { }
            }
            return now.TimeOfDay;
        }
    }
}

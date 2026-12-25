using System.Globalization;
using System.Text.RegularExpressions;

namespace DoWhatta.API.Product.Apps.Konnet.Features.Bookings
{
    /// <summary>Settings <c>Booking:Cancellation</c>. Both are meant to be changed: they are not decided business terms.</summary>
    public sealed class CancellationOptions
    {
        public const string Section = "Booking:Cancellation";
        /// <summary>A brand that cancels fewer than this many hours before the booking starts pays the charge. Null or 0 switches the charge off.</summary>
        public double? FreeUntilHoursBefore { get; set; }
        /// <summary>The charge as a percentage of the booking amount. Null or 0 switches the charge off.</summary>
        public decimal? ChargePercent { get; set; }
    }

    /// <summary>
    /// The late-cancellation charge of a booking. The booking's start is its date plus the first time in its slot text
    /// ("10:00-12:00", "10:00 AM - 12:00 PM", "6pm"); when no start time can be read it is the start of the booking date.
    /// Time is read in the <c>Booking:TimeZone</c> zone, as for "today". Only a record: nothing collects or refunds money.
    /// </summary>
    public static class CancellationPolicy
    {
        private static readonly Regex Start = new(@"^\s*(\d{1,2})(?::(\d{2}))?\s*([AaPp][Mm])?", RegexOptions.Compiled);

        public static CancellationOptions? From(Microsoft.Extensions.Configuration.IConfiguration? config) =>
            config?.GetSection(CancellationOptions.Section).Get<CancellationOptions>();

        public static DateTime StartOf(DateTime bookingDate, string? timeSlot)
        {
            var day = bookingDate.Date;
            if (timeSlot is null || Start.Match(timeSlot) is not { Success: true } m) return day;
            var hour = int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
            var minute = m.Groups[2].Success ? int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture) : 0;
            if (m.Groups[3].Success)
            {
                if (hour is < 1 or > 12) return day;
                hour %= 12;
                if (string.Equals(m.Groups[3].Value, "pm", StringComparison.OrdinalIgnoreCase)) hour += 12;
            }
            return hour > 23 || minute > 59 ? day : day.AddHours(hour).AddMinutes(minute);
        }

        /// <summary>The charge if the booking is cancelled at <paramref name="utcNow"/>; 0 when free or when the settings are off.</summary>
        public static decimal Charge(decimal amount, DateTime bookingDate, string? timeSlot, CancellationOptions? options, string? timeZoneId, DateTime? utcNow = null)
        {
            if (options is not { FreeUntilHoursBefore: > 0, ChargePercent: > 0 }) return 0m;
            var now = Now(timeZoneId, utcNow ?? DateTime.UtcNow);
            var hoursLeft = (StartOf(bookingDate, timeSlot) - now).TotalHours;
            if (hoursLeft >= options.FreeUntilHoursBefore) return 0m;
            return Math.Round(amount * options.ChargePercent.Value / 100m, 2, MidpointRounding.AwayFromZero);
        }

        private static DateTime Now(string? timeZoneId, DateTime utcNow)
        {
            utcNow = DateTime.SpecifyKind(utcNow, DateTimeKind.Utc);
            if (!string.IsNullOrWhiteSpace(timeZoneId))
            {
                try { return TimeZoneInfo.ConvertTimeFromUtc(utcNow, TimeZoneInfo.FindSystemTimeZoneById(timeZoneId.Trim())); }
                catch (TimeZoneNotFoundException) { }
                catch (InvalidTimeZoneException) { }
            }
            return utcNow;
        }

        /// <summary>What the brand is told before it confirms. Never says a payment is taken: it is a charge that is recorded.</summary>
        public static string? Note(decimal charge, decimal amount, CancellationOptions? options) =>
            charge <= 0 ? null
            : $"Cancelling now carries a late-cancellation charge of {charge:0.##} ({options?.ChargePercent:0.##}% of {amount:0.##}), recorded on the booking. The app does not take payment.";
    }
}

using DoWhatta.API.Product.Apps.Konnet.Features.Bookings;
using Xunit;

namespace DoWhatta.API.Product.Tests
{
    public class CancellationPolicyTests
    {
        private static readonly CancellationOptions On = new() { FreeUntilHoursBefore = 48, ChargePercent = 50 };
        private static readonly DateTime Day = new(2026, 12, 30);

        [Theory]
        [InlineData("10:00-12:00", 10, 0)]
        [InlineData("10:30 AM - 12:00 PM", 10, 30)]
        [InlineData("6pm", 18, 0)]
        [InlineData("12 AM", 0, 0)]
        [InlineData("Evening", 0, 0)]
        [InlineData("25:00-26:00", 0, 0)]
        [InlineData(null, 0, 0)]
        public void The_start_is_the_first_time_in_the_slot_or_the_start_of_the_day(string? slot, int hour, int minute) =>
            Assert.Equal(Day.AddHours(hour).AddMinutes(minute), CancellationPolicy.StartOf(Day, slot));

        [Fact]
        public void Less_than_the_free_window_before_the_start_costs_the_percentage_of_the_amount()
        {
            var start = new DateTime(2026, 12, 30, 10, 0, 0);
            Assert.Equal(1250m, CancellationPolicy.Charge(2500m, Day, "10:00-12:00", On, "UTC", start.AddHours(-47)));
            Assert.Equal(0m, CancellationPolicy.Charge(2500m, Day, "10:00-12:00", On, "UTC", start.AddHours(-48)));
            Assert.Equal(0m, CancellationPolicy.Charge(2500m, Day, "10:00-12:00", On, "UTC", start.AddHours(-100)));
            Assert.Equal(1250m, CancellationPolicy.Charge(2500m, Day, "10:00-12:00", On, "UTC", start.AddHours(-1)));
        }

        [Fact]
        public void The_zone_decides_what_the_clock_says()
        {
            // 2026-12-28 06:00 UTC is 11:30 in India: 46.5 hours before a 10:00 start on the 30th, so late there but free in UTC (52 h).
            var now = new DateTime(2026, 12, 28, 6, 0, 0, DateTimeKind.Utc);
            Assert.Equal(1250m, CancellationPolicy.Charge(2500m, Day, "10:00-12:00", On, "Asia/Kolkata", now));
            Assert.Equal(0m, CancellationPolicy.Charge(2500m, Day, "10:00-12:00", On, "UTC", now));
        }

        [Fact]
        public void Without_settings_or_with_either_one_off_there_is_no_charge_and_no_note()
        {
            var late = new DateTime(2026, 12, 30, 9, 0, 0, DateTimeKind.Utc);
            Assert.Equal(0m, CancellationPolicy.Charge(2500m, Day, "10:00", null, "UTC", late));
            Assert.Equal(0m, CancellationPolicy.Charge(2500m, Day, "10:00", new CancellationOptions { FreeUntilHoursBefore = 48 }, "UTC", late));
            Assert.Equal(0m, CancellationPolicy.Charge(2500m, Day, "10:00", new CancellationOptions { ChargePercent = 50 }, "UTC", late));
            Assert.Null(CancellationPolicy.Note(0m, 2500m, On));
        }

        [Fact]
        public void The_note_says_the_charge_is_recorded_not_taken()
        {
            var note = CancellationPolicy.Note(1250m, 2500m, On)!;
            Assert.Contains("1250", note);
            Assert.Contains("recorded", note);
            Assert.Contains("does not take payment", note);
        }
    }
}

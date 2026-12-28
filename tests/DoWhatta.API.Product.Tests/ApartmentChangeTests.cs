using DoWhatta.API.Product.Apps.Konnet.Features.Apartmentss;
using DoWhatta.Platform.Entities;
using Xunit;

namespace DoWhatta.API.Product.Tests
{
    /// <summary>The apartment change trail: what counts as a change, and what Admin sees.</summary>
    public class ApartmentChangeTests
    {
        private static readonly ApartmentChangeLog Log = new(null!);

        private static Apartments Apt() => new() { Id = 1, ApartmentName = "Palm", Address = "1 Rd", City = "Pune", BookingCharges = 500m, BookingWindowDays = 30, Photos = "a,b" };

        [Fact]
        public void A_save_with_no_difference_has_no_changed_fields()
        {
            var a = Apt();
            Assert.Empty(ApartmentChangeLog.Diff(Log.Snapshot(a), Log.Snapshot(a)));
        }

        [Fact]
        public void Changed_fields_carry_old_and_new_values()
        {
            var a = Apt();
            var before = Log.Snapshot(a);
            a.BookingCharges = 750m;
            a.City = "Mumbai";
            a.Photos = "a";
            var diff = ApartmentChangeLog.Diff(before, Log.Snapshot(a));
            Assert.Equal(["City", "BookingCharges", "Photos"], diff.Select(d => d.Field));
            Assert.Equal(new FieldChange("BookingCharges", "500", "750"), diff.Single(d => d.Field == "BookingCharges"));
        }

        [Fact]
        public void Empty_text_and_null_are_the_same_value()
        {
            var a = Apt();
            a.Email = "";
            var before = Log.Snapshot(a);
            a.Email = null;
            Assert.Empty(ApartmentChangeLog.Diff(before, Log.Snapshot(a)));
        }

        [Fact]
        public void The_summary_reads_as_one_line()
        {
            var a = Apt();
            var before = Log.Snapshot(a);
            a.BookingCharges = 750m;
            a.Email = "a@b.com";
            var line = ApartmentChangeLog.Summary(ApartmentChange.Updated, ApartmentChangeLog.Diff(before, Log.Snapshot(a)));
            Assert.Equal("Email: empty to a@b.com; Booking charges: 500 to 750", line);
            Assert.Equal("Apartment deleted", ApartmentChangeLog.Summary(ApartmentChange.Deleted, []));
        }
    }
}

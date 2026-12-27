namespace DoWhatta.API.Product.Apps.Konnet.Features.Bookings
{
    /// <summary>
    /// When an apartment's partner (or the Admin) may confirm or decline a booking. One place, so the screens' buttons
    /// (CanConfirm / CanDecline on the booking rows) and the endpoints agree. A brand's request starts Pending; Confirm moves it
    /// to Confirmed, Decline to Cancelled (which frees the slot) with no charge.
    /// </summary>
    public static class BookingResponseRules
    {
        private static bool Is(string? status, string value) => string.Equals(status?.Trim(), value, StringComparison.OrdinalIgnoreCase);

        public static bool IsPending(string? status) => Is(status, "Pending");
        public static bool IsConfirmed(string? status) => Is(status, "Confirmed");
        public static bool IsCancelled(string? status) => Is(status, "Cancelled");

        /// <summary>A pending request whose date has not passed (in the product's time zone, see <see cref="BookingClock"/>).</summary>
        public static bool CanConfirm(string? status, DateTime bookingDate, DateTime today) => IsPending(status) && bookingDate.Date >= today.Date;

        /// <summary>Any request still waiting for an answer, even one whose date has passed, so it can be cleared.</summary>
        public static bool CanDecline(string? status) => IsPending(status);
    }
}

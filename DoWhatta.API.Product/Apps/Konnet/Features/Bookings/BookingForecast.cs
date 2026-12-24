namespace DoWhatta.API.Product.Apps.Konnet.Features.Bookings
{
    /// <summary>
    /// The booking forecast: a plain average, so anyone can check it by hand. It looks at the bookings whose date fell in the
    /// last <see cref="WeeksLookedAt"/> weeks (before today, cancelled ones left out) and says "about the same number of
    /// bookings per week" for the next <see cref="WeeksAhead"/> weeks.
    /// It is an estimate and says so. With fewer than <see cref="MinBookings"/> bookings, or bookings in fewer than
    /// <see cref="MinActiveWeeks"/> of those weeks, there is too little history: no numbers are given, only the reason.
    /// </summary>
    public static class BookingForecast
    {
        public const int WeeksLookedAt = 8;
        public const int WeeksAhead = 4;
        public const int MinBookings = 5;
        public const int MinActiveWeeks = 3;

        public static string Method => $"Average of the last {WeeksLookedAt} weeks";

        /// <summary>
        /// <paramref name="pastBookingDates"/> are the dates of the non-cancelled bookings in the look-back window (the caller
        /// filters by window); <paramref name="alreadyBooked"/> is the real count of non-cancelled bookings in the next weeks.
        /// </summary>
        public static ForecastResult Estimate(IReadOnlyCollection<DateTime> pastBookingDates, DateTime today, int alreadyBooked, string scope)
        {
            var from = today.Date.AddDays(-7 * WeeksLookedAt);
            var inWindow = pastBookingDates.Select(d => d.Date).Where(d => d >= from && d < today.Date).ToList();
            var activeWeeks = inWindow.Select(d => (d - from).Days / 7).Distinct().Count();

            if (inWindow.Count < MinBookings || activeWeeks < MinActiveWeeks)
            {
                return new ForecastResult(true, false,
                    $"Not enough bookings yet to estimate: {inWindow.Count} in the last {WeeksLookedAt} weeks, in {activeWeeks} of those weeks. " +
                    $"An estimate needs at least {MinBookings} bookings spread over {MinActiveWeeks} different weeks.",
                    Method, scope, inWindow.Count, WeeksLookedAt, null, null, alreadyBooked);
            }

            var perWeek = (double)inWindow.Count / WeeksLookedAt;
            var expected = (int)Math.Round(perWeek * WeeksAhead, MidpointRounding.AwayFromZero);
            return new ForecastResult(true, true,
                $"Estimate, not a promise: {inWindow.Count} bookings in the last {WeeksLookedAt} weeks, so about {perWeek:0.#} a week.",
                Method, scope, inWindow.Count, WeeksLookedAt, Math.Round(perWeek, 1), expected, alreadyBooked);
        }
    }

    /// <summary>
    /// What the forecast says. <see cref="IsEstimate"/> is always true, so a screen can label it. When <see cref="EnoughData"/>
    /// is false the two expected numbers are null (shown as a dash), never a made-up value, and <see cref="Message"/> says why.
    /// </summary>
    public sealed record ForecastResult(bool IsEstimate, bool EnoughData, string Message, string Method, string Scope,
        int BasedOnBookings, int WeeksLookedAt, double? ExpectedPerWeek, int? ExpectedNextFourWeeks, int AlreadyBookedNextFourWeeks);
}

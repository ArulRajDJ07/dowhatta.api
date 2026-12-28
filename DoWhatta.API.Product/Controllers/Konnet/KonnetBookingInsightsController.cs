using DoWhatta.API.Product.Apps.Konnet.Features.Bookings;
using DoWhatta.API.Product.Apps.Konnet.Features.Home;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoWhatta.API.Product.Controllers.Konnet
{
    /// <summary>
    /// Booking views worked out from the bookings that exist: the Admin list with names, the heatmap calendar, event
    /// popularity, the forecast, and one booking's details with its forecast. The pages name these URLs in their sections'
    /// WorkflowJson (OnLoad callApi). <c>date</c> is the app's local day (yyyy-MM-dd); it defaults to today in UTC.
    /// Admin sees everything; an apartment partner only the apartments with their number as contact (403 for anything else,
    /// and for an apartment that is not theirs); other roles get 403.
    /// </summary>
    [Authorize]
    [Route("api/product/konnet/bookings")]
    [ApiController]
    public class KonnetBookingInsightsController(IKonnetBookingInsightsService insights) : ControllerBase
    {
        /// <summary>Every booking with brand, apartment, partner and event names. Admin only. <c>status</c> keeps one status.</summary>
        [HttpGet("admin")]
        public async Task<ActionResult<List<AdminBookingRow>>> Admin([FromQuery] string? status, CancellationToken ct)
        {
            if (!KonnetCaller.From(User).IsAdmin) return Denied("Only the Admin role can see every booking.");
            return await insights.AdminList(status, ct);
        }

        /// <summary>One row per day for <c>months</c> months (default 2, at most 6) from the month of <c>date</c>, with the live booking count.</summary>
        [HttpGet("heatmap")]
        public async Task<ActionResult<List<HeatmapDay>>> Heatmap([FromQuery] DateTime? date, [FromQuery] int? months, [FromQuery] int? apartmentId, CancellationToken ct) =>
            await insights.Heatmap(KonnetCaller.From(User), date ?? DateTime.UtcNow, months ?? 2, apartmentId, ct) is { } days ? days : Denied(NoFigures);

        /// <summary>Events by number of live bookings at the caller's apartments.</summary>
        [HttpGet("popularity")]
        public async Task<ActionResult<List<EventPopularity>>> Popularity([FromQuery] int? apartmentId, CancellationToken ct) =>
            await insights.Popularity(KonnetCaller.From(User), apartmentId, ct) is { } list ? list : Denied(NoFigures);

        /// <summary>The booking forecast, an estimate: expected bookings for the next four weeks, or why there is too little data.</summary>
        [HttpGet("forecast")]
        public async Task<ActionResult<ForecastResult>> Forecast([FromQuery] DateTime? date, [FromQuery] int? apartmentId, CancellationToken ct) =>
            await insights.Forecast(KonnetCaller.From(User), date ?? DateTime.UtcNow, apartmentId, ct) is { } f ? f : Denied(NoFigures);

        /// <summary>One booking with names and its apartment's forecast. 404 when it does not exist or is not the caller's to see.</summary>
        [HttpGet("{id:int}")]
        public async Task<ActionResult<BookingDetail>> Detail(int id, [FromQuery] DateTime? date, CancellationToken ct)
        {
            var caller = KonnetCaller.From(User);
            if (!caller.IsAdmin && !(caller.Is(KonnetCaller.ApartmentPartner) && caller.Mobile is not null)) return Denied(NoFigures);
            return await insights.Detail(caller, date ?? DateTime.UtcNow, id, ct) is { } d ? d : NotFound();
        }

        private const string NoFigures = "Only the Admin role and an apartment partner (for their own apartments) can see these booking figures.";

        private ObjectResult Denied(string message) =>
            Problem(message, statusCode: StatusCodes.Status403Forbidden, title: "Forbidden");
    }
}

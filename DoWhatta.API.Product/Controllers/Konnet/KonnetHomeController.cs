using DoWhatta.API.Product.Apps.Konnet.Features.Home;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoWhatta.API.Product.Controllers.Konnet
{
    /// <summary>
    /// Data for the Konnet role home pages (home/field-partner, home/apartment-partner, brand/dashboard) and the admin dashboard.
    /// The pages name these URLs in their sections' WorkflowJson (OnLoad callApi). <c>date</c> is the app's local
    /// day (yyyy-MM-dd); it defaults to today in the product's time zone (setting Booking:TimeZone, e.g. Asia/Kolkata), UTC if unset.
    /// </summary>
    [Authorize]
    [Route("api/product/konnet/home")]
    [ApiController]
    public class KonnetHomeController(IKonnetHomeService home, IConfiguration config) : ControllerBase
    {
        private DateTime Today() => DoWhatta.API.Product.Apps.Konnet.Features.Bookings.BookingClock.Today(config[DoWhatta.API.Product.Apps.Konnet.Features.Bookings.BookingClock.Setting]);

        /// <summary>The signed-in field partner's home. Profile is null until onboarding has created their record.</summary>
        [HttpGet("field-partner")]
        public async Task<ActionResult<FieldPartnerHome>> FieldPartner([FromQuery] DateTime? date, CancellationToken ct)
        {
            var caller = KonnetCaller.From(User);
            if (caller.Mobile is null) return NoMobile();
            return await home.FieldPartner(caller, date ?? Today(), ct);
        }

        /// <summary>The signed-in apartment partner's home: apartments with their number as contact, and bookings for them.</summary>
        [HttpGet("apartment-partner")]
        public async Task<ActionResult<ApartmentPartnerHome>> ApartmentPartner([FromQuery] DateTime? date, CancellationToken ct)
        {
            var caller = KonnetCaller.From(User);
            if (caller.Mobile is null) return NoMobile();
            return await home.ApartmentPartner(caller, date ?? Today(), ct);
        }

        /// <summary>The signed-in brand partner's summary: upcoming, pending and confirmed bookings and the upcoming amount, for the brands with their number as phone.</summary>
        [HttpGet("brand-partner")]
        public async Task<ActionResult<BrandPartnerHome>> BrandPartner([FromQuery] DateTime? date, CancellationToken ct)
        {
            var caller = KonnetCaller.From(User);
            if (caller.Mobile is null) return NoMobile();
            return await home.BrandPartner(caller, date ?? Today(), ct);
        }

        /// <summary>Counts, today's task progress and today's task locations. Admin only.</summary>
        [HttpGet("admin")]
        public async Task<ActionResult<AdminHome>> Admin([FromQuery] DateTime? date, CancellationToken ct)
        {
            if (!KonnetCaller.From(User).IsAdmin)
                return Problem("Only the Admin role can open the admin dashboard.", statusCode: StatusCodes.Status403Forbidden, title: "Forbidden");
            return await home.Admin(date ?? Today(), ct);
        }

        private ObjectResult NoMobile() =>
            Problem("Sign in with your mobile number (OTP) first.", statusCode: StatusCodes.Status403Forbidden, title: "Forbidden");
    }
}

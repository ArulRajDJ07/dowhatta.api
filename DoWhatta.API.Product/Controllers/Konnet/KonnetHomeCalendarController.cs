using DoWhatta.API.Product.Apps.Konnet.Features.Home;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoWhatta.API.Product.Controllers.Konnet
{
    /// <summary>The apartment partner's booking calendar for the home: one row per day, ready to draw. <c>days</c> (default 14, at most 31) and <c>date</c> (the app's local day) come from the section's metadata.</summary>
    [Authorize]
    [Route("api/product/konnet/home/apartment-partner/calendar")]
    [ApiController]
    public class KonnetHomeCalendarController(IKonnetCalendarService calendar) : ControllerBase
    {
        [HttpGet]
        public async Task<ActionResult<List<CalendarDay>>> Get([FromQuery] DateTime? date, [FromQuery] int? days, CancellationToken ct)
        {
            var caller = KonnetCaller.From(User);
            if (caller.Mobile is null || !(caller.Is(KonnetCaller.ApartmentPartner) || caller.IsAdmin))
                return Problem("Sign in with your mobile number as an apartment partner first.", statusCode: StatusCodes.Status403Forbidden, title: "Forbidden");
            return await calendar.ApartmentPartner(caller, date ?? DateTime.UtcNow, days ?? KonnetCalendarService.DefaultDays, ct) ?? [];
        }
    }
}

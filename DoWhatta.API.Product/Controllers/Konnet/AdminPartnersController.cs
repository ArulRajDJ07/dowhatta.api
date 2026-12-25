using DoWhatta.API.Product.Apps.Konnet.Features.Home;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoWhatta.API.Product.Controllers.Konnet
{
    /// <summary>
    /// The Admin's partner list and partner page. Admin only: partner details, phone numbers and positions go to no other role.
    /// <c>date</c> is the app's local day (yyyy-MM-dd); it defaults to today in UTC.
    /// </summary>
    [Authorize]
    [Route("api/product/konnet/partners")]
    [ApiController]
    public class AdminPartnersController(IAdminPartnerOverviewService overview) : ControllerBase
    {
        /// <summary>Every partner as a card: name, city, photo, approval status and today's task summary. No contact or bank details.</summary>
        [HttpGet]
        public async Task<ActionResult<List<PartnerListItem>>> List([FromQuery] DateTime? date, CancellationToken ct)
        {
            if (!KonnetCaller.From(User).IsAdmin) return Forbidden("Only Admin can see the partner list.");
            return await overview.List(date ?? DateTime.UtcNow, ct);
        }

        /// <summary>One partner: profile, today's and overall progress, current task, all tasks and (when shared and fresh) their position.</summary>
        [HttpGet("{id:int}")]
        public async Task<ActionResult<PartnerDetail>> Detail(int id, [FromQuery] DateTime? date, CancellationToken ct)
        {
            if (!KonnetCaller.From(User).IsAdmin) return Forbidden("Only Admin can open a partner's page.");
            var now = DateTime.UtcNow;
            return await overview.Detail(id, date ?? now, now, ct) is { } detail ? detail : NotFound();
        }

        private ObjectResult Forbidden(string why) => Problem(why, statusCode: StatusCodes.Status403Forbidden, title: "Forbidden");
    }
}

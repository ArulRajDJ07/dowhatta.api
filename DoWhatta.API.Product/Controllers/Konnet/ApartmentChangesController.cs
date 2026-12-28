using DoWhatta.API.Product.Apps.Konnet.Features.Apartmentss;
using DoWhatta.API.Product.Apps.Konnet.Features.Home;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoWhatta.API.Product.Controllers.Konnet
{
    /// <summary>
    /// What partners added, edited or deleted on apartments, for Admin to review. Admin only: the old and new values include
    /// contact details.
    /// </summary>
    [Authorize]
    [Route("api/product/konnet/apartment-changes")]
    [ApiController]
    public class ApartmentChangesController(IApartmentChangeLog log) : ControllerBase
    {
        /// <summary>Changes newest first. <c>status</c>: "attention" (default, not reviewed yet), "reviewed" or "all".</summary>
        [HttpGet]
        public async Task<ActionResult<List<ApartmentChangeItem>>> List([FromQuery] string? status, [FromQuery] int? apartmentId, [FromQuery] int take = 50, CancellationToken ct = default)
        {
            if (!KonnetCaller.From(User).IsAdmin) return Forbidden("Only Admin can see apartment changes.");
            var key = (status ?? "attention").ToLowerInvariant();
            if (key is not ("attention" or "reviewed" or "all")) return BadRequest("status must be attention, reviewed or all.");
            bool? needs = key == "all" ? null : key == "attention";
            return await log.List(needs, apartmentId, take, ct);
        }

        /// <summary>The number to show on the Admin dashboard: changes not reviewed yet.</summary>
        [HttpGet("count")]
        public async Task<ActionResult<ApartmentChangeCount>> Count(CancellationToken ct)
        {
            if (!KonnetCaller.From(User).IsAdmin) return Forbidden("Only Admin can see apartment changes.");
            return new ApartmentChangeCount(await log.CountNeedingAttention(ct));
        }

        /// <summary>Marks one change as reviewed.</summary>
        [HttpPost("{id:int}/review")]
        public async Task<IActionResult> Review(int id, CancellationToken ct)
        {
            var caller = KonnetCaller.From(User);
            if (!caller.IsAdmin) return Forbidden("Only Admin can review apartment changes.");
            return await log.MarkReviewed(id, caller, ct) ? NoContent() : NotFound();
        }

        /// <summary>Marks every change not yet reviewed as reviewed, or only one apartment's when <c>apartmentId</c> is given.</summary>
        [HttpPost("review-all")]
        public async Task<ActionResult<ApartmentChangeReviewed>> ReviewAll([FromQuery] int? apartmentId, CancellationToken ct)
        {
            var caller = KonnetCaller.From(User);
            if (!caller.IsAdmin) return Forbidden("Only Admin can review apartment changes.");
            return new ApartmentChangeReviewed(await log.MarkAllReviewed(apartmentId, caller, ct));
        }

        private ObjectResult Forbidden(string why) => Problem(why, statusCode: StatusCodes.Status403Forbidden, title: "Forbidden");
    }

    public sealed record ApartmentChangeCount(int NeedingAttention);
    public sealed record ApartmentChangeReviewed(int Reviewed);
}

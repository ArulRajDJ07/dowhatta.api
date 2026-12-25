using DoWhatta.API.Studio.AiBuilder;
using DoWhatta.Platform.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoWhatta.API.Controllers
{
    /// <summary>
    /// Drafts of changes to a product's pages, sections, fields, menus, save configs and workflows. The AI builder
    /// writes a draft from an ask (or a person sends the items); nothing changes until a person approves it.
    /// Approving writes the items to the metadata; the next publish ships them and lists the draft in the manifest.
    /// New columns are never written by a draft: they come back as NeedsCodeBuilder, for the code builder.
    /// </summary>
    [Route("api/studio/products/{productId:int}/drafts")]
    [ApiController]
    [Authorize(Policy = DoWhatta.API.Security.StudioBuilderPolicy.Name)]
    public class AiDraftsController(IAiDraftService service) : ControllerBase
    {
        /// <summary>Drafts of the product, newest first, without their items.</summary>
        [HttpGet]
        public Task<List<AiDraftResponse>> List(int productId, [FromQuery] AiDraftStatus? status, CancellationToken ct) =>
            service.List(productId, status, ct);

        [HttpGet("{draftId:int}")]
        public Task<AiDraftResponse> Get(int productId, int draftId, CancellationToken ct) => service.Get(productId, draftId, ct);

        /// <summary>
        /// Writes a draft. With items: stored as given. Without: the AI builder writes it from the ask, which can take
        /// a minute. 503 when the AI builder has no API key.
        /// </summary>
        [HttpPost]
        [ProducesResponseType(typeof(AiDraftResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
        public async Task<ActionResult<AiDraftResponse>> Create(int productId, [FromBody] CreateDraftRequest request, CancellationToken ct)
        {
            try
            {
                return await service.Create(productId, request, ct);
            }
            catch (AiBuilderNotConfiguredException ex)
            {
                return Problem(ex.Message, statusCode: StatusCodes.Status503ServiceUnavailable, title: "AI builder not configured");
            }
        }

        /// <summary>Checks the draft against the product as it is now, without changing anything.</summary>
        [HttpPost("{draftId:int}/check")]
        public Task<DraftValidation> Check(int productId, int draftId, CancellationToken ct) => service.Check(productId, draftId, ct);

        /// <summary>Takes one item out of a proposed draft before approving it.</summary>
        [HttpDelete("{draftId:int}/items/{itemId:int}")]
        public Task<AiDraftResponse> RemoveItem(int productId, int draftId, int itemId, CancellationToken ct) =>
            service.RemoveItem(productId, draftId, itemId, ct);

        /// <summary>Applies the draft to the product's metadata. 400 with the problems when it would add publish errors.</summary>
        [HttpPost("{draftId:int}/approve")]
        [ProducesResponseType(typeof(AiDraftResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(DraftValidation), StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<AiDraftResponse>> Approve(int productId, int draftId, [FromBody] ReviewRequest? request, CancellationToken ct)
        {
            try
            {
                return await service.Approve(productId, draftId, request ?? new ReviewRequest(), ct);
            }
            catch (DraftValidationException ex)
            {
                return BadRequest(ex.Validation);
            }
        }

        [HttpPost("{draftId:int}/reject")]
        public Task<AiDraftResponse> Reject(int productId, int draftId, [FromBody] ReviewRequest? request, CancellationToken ct) =>
            service.Reject(productId, draftId, request ?? new ReviewRequest(), ct);
    }
}

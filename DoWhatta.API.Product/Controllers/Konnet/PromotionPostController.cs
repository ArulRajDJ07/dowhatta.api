using DoWhatta.API.Product.Apps.Konnet.Features.Home;
using DoWhatta.API.Product.Apps.Konnet.Features.PromotionPosts;
using DoWhatta.API.Product.Data.Konnet.Repositories.Interfaces;
using DoWhatta.Platform.DTO.Features.PromotionPosts.Models;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoWhatta.API.Product.Controllers.Konnet
{
    [Authorize]
    [Route("api/product/[controller]")]
    [ApiController]
    public class PromotionPostController(IMediator mediator, IPromotionRepliesService replies, IPromotionPostRepository posts, IBrandRepository brands) : ControllerBase
    {
        [HttpGet("GetAll")]
        public async Task<List<PromotionPostResponse>> GetAll() =>
            await mediator.Send(new FindAllPromotionPostQuery());

        /// <summary>The promotion posts the caller may see (an apartment partner: open posts; a brand: its own; Admin: all), with their own answer.</summary>
        [HttpGet("requests")]
        public async Task<ActionResult<List<PromotionRequestItem>>> Requests(CancellationToken ct) =>
            await replies.ListFor(KonnetCaller.From(User), ct);

        /// <summary>Campaign Details: the post, its brand and the conversation the caller may see.</summary>
        [HttpGet("{id:int}/details")]
        public async Task<ActionResult<CampaignDetails>> Details(int id, CancellationToken ct) =>
            Answer(await replies.Details(KonnetCaller.From(User), id, ct));

        /// <summary>The conversation of Campaign Details as a list (what the caller may see), for a list section.</summary>
        [HttpGet("{id:int}/replies")]
        public async Task<ActionResult<List<PromotionReplyItem>>> Replies(int id, CancellationToken ct)
        {
            var outcome = await replies.Details(KonnetCaller.From(User), id, ct);
            return outcome.Ok ? outcome.Value!.Replies : NotFound();
        }

        /// <summary>
        /// Accept, Negotiate or Reject (apartment partner, for their own apartment) or Comment (the post's brand). See
        /// <see cref="PromotionRepliesService"/> for the rules. 403 when the caller may not, 404 when they cannot see the post,
        /// 409 when the post is closed.
        /// </summary>
        [HttpPost("{id:int}/reply")]
        public async Task<ActionResult<CampaignDetails>> Reply(int id, [FromBody] PromotionReplyRequest request, CancellationToken ct) =>
            Answer(await replies.Reply(KonnetCaller.From(User), id, request, ct));

        /// <summary>Posts a promotion. The brand is the caller's own (Admin may name one); a brand cannot post for another brand.</summary>
        [HttpPost]
        public async Task<ActionResult<PromotionPostResponse>> Create([FromBody] AddPromotionPostRequest request, CancellationToken ct)
        {
            var caller = KonnetCaller.From(User);
            if (!caller.IsAdmin)
            {
                var brand = (await brands.FindAllAsync(ct)).Where(b => caller.IsMine(b.Phone)).OrderBy(b => b.Id).FirstOrDefault();
                if (brand is null) return Problem("There is no brand partner profile for your number, so you cannot post a promotion.", statusCode: StatusCodes.Status403Forbidden, title: "Forbidden");
                if (DoWhatta.API.Product.Apps.Konnet.Features.Brands.BrandApproval.Blocked(brand))
                    return Problem(DoWhatta.API.Product.Apps.Konnet.Features.Brands.BrandApproval.Message(brand), statusCode: StatusCodes.Status403Forbidden, title: "Forbidden");
                request.BrandId = brand.Id;
            }
            return await mediator.Send(new AddPromotionPostCommand(request), ct);
        }

        /// <summary>Changes a promotion. Only the brand that posted it, or Admin; the brand cannot be changed.</summary>
        [HttpPut("{id}")]
        public async Task<ActionResult<PromotionPostResponse>> Update(int id, [FromBody] AddPromotionPostRequest request, CancellationToken ct)
        {
            var post = (await posts.FindAllAsync(p => p.Id == id, ct)).FirstOrDefault();
            if (post is null) return NotFound();
            var caller = KonnetCaller.From(User);
            if (!caller.IsAdmin)
            {
                var brand = (await brands.FindAllAsync(b => b.Id == post.BrandId, ct)).FirstOrDefault();
                if (brand is null || !caller.IsMine(brand.Phone))
                    return Problem("Only the brand that posted this promotion can change it.", statusCode: StatusCodes.Status403Forbidden, title: "Forbidden");
            }
            request.Id = id;
            request.BrandId = post.BrandId;
            return await mediator.Send(new UpdatePromotionPostCommand(request), ct);
        }

        private ActionResult<T> Answer<T>(Outcome<T> outcome)
        {
            if (outcome.Ok) return outcome.Value!;
            if (outcome.Status == StatusCodes.Status404NotFound) return NotFound();
            if (outcome.Status == StatusCodes.Status400BadRequest)
                return ValidationProblem(new ValidationProblemDetails(new Dictionary<string, string[]> { [outcome.Field ?? "request"] = [outcome.Error!] })
                    { Status = 400, Title = "One or more validation errors occurred." });
            return Problem(outcome.Error, statusCode: outcome.Status, title: outcome.Status == 403 ? "Forbidden" : "Conflict");
        }
    }
}

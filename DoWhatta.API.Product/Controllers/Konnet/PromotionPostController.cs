using DoWhatta.API.Product.Apps.Konnet.Features.PromotionPosts;
using DoWhatta.Platform.DTO.Features.PromotionPosts.Models;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoWhatta.API.Product.Controllers.Konnet
{
    [Authorize]
    [Route("api/product/[controller]")]
    [ApiController]
    public class PromotionPostController(IMediator mediator) : ControllerBase
    {
        [HttpGet("GetAll")]
        public async Task<List<PromotionPostResponse>> GetAll() =>
            await mediator.Send(new FindAllPromotionPostQuery());

        [HttpPost]
        public async Task<PromotionPostResponse> Create([FromBody] AddPromotionPostRequest request) =>
            await mediator.Send(new AddPromotionPostCommand(request));

        [HttpPut("{id}")]
        public async Task<PromotionPostResponse> Update(int id, [FromBody] AddPromotionPostRequest request)
        {
            request.Id = id;
            return await mediator.Send(new UpdatePromotionPostCommand(request));
        }
    }
}

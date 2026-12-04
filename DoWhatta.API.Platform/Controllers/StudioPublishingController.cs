using DoWhatta.API.Studio.Publishing.Command;
using DoWhatta.API.Studio.Publishing.Models;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoWhatta.API.Controllers
{
    [Route("api/studio/publishing")]
    [ApiController]
    [Authorize]
    public class StudioPublishingController(IMediator mediator) : ControllerBase
    {
        #region Endpoints

        [HttpPost("publish/{productId:int}")]
        public async Task<PublishApplicationContextResponse> Publish(int productId)
        {
            return await mediator.Send(new PublishApplicationContextCommand(productId));
        }

        #endregion
    }
}

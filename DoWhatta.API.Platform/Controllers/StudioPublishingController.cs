using DoWhatta.API.Studio.Publishing.Command;
using DoWhatta.API.Studio.Publishing.Models;
using DoWhatta.API.Studio.Publishing.Validation;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoWhatta.API.Controllers
{
    [Route("api/studio/publishing")]
    [ApiController]
    [Authorize(Policy = DoWhatta.API.Security.StudioBuilderPolicy.Name)]
    public class StudioPublishingController(IMediator mediator) : ControllerBase
    {
        #region Endpoints

        /// <summary>Validates, then stores a new snapshot version. 400 with the validation result when blocked.</summary>
        [HttpPost("publish/{productId:int}")]
        [ProducesResponseType(typeof(PublishApplicationContextResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(PublishValidationResult), StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<PublishApplicationContextResponse>> Publish(int productId)
        {
            try
            {
                return await mediator.Send(new PublishApplicationContextCommand(productId));
            }
            catch (PublishValidationException ex)
            {
                return BadRequest(ex.Result);
            }
        }

        /// <summary>Runs the publish checks without publishing.</summary>
        [HttpGet("validate/{productId:int}")]
        public async Task<PublishValidationResult> Validate(int productId) =>
            await mediator.Send(new ValidatePublishQuery(productId));

        #endregion
    }
}

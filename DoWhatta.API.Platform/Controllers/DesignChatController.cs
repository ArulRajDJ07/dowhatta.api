using DoWhatta.API.Studio.AiBuilder;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoWhatta.API.Controllers
{
    /// <summary>
    /// "Design by AI": a chat in which a Studio builder describes a feature, the AI asks questions and proposes changes to the product's
    /// metadata, and the builder accepts them. Nothing is saved until accept. Studio builders only.
    /// </summary>
    [Route("api/studio/products/{productId:int}/design-chat")]
    [ApiController]
    [Authorize(Policy = DoWhatta.API.Security.StudioBuilderPolicy.Name)]
    public class DesignChatController(IDesignChatService service) : ControllerBase
    {
        /// <summary>Whether the AI builder can answer, and which provider does ("claude", or "standin" for the scripted stand-in).</summary>
        [HttpGet("config")]
        public DesignChatConfig Config(int productId) => service.Config();

        /// <summary>
        /// One turn of the chat. Send the whole conversation each time, plus the proposal now on the canvas (pendingItems). The answer is a
        /// question, a proposal (all items, not only the new ones), or both. Can take a minute.
        /// </summary>
        [HttpPost("message")]
        public Task<DesignChatResponse> Message(int productId, [FromBody] DesignChatRequest request, CancellationToken ct) =>
            service.Message(productId, request, ct);

        /// <summary>
        /// Writes the accepted items to the product's metadata, as a draft that is applied at once. 400 with the problems (errors, warnings)
        /// when the items would add publish errors; nothing is written then.
        /// </summary>
        [HttpPost("accept")]
        [ProducesResponseType(typeof(DesignChatAccepted), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(DraftValidation), StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<DesignChatAccepted>> Accept(int productId, [FromBody] DesignChatAcceptRequest request, CancellationToken ct)
        {
            try
            {
                return await service.Accept(productId, request, ct);
            }
            catch (DraftValidationException ex)
            {
                return BadRequest(ex.Validation);
            }
        }
    }
}

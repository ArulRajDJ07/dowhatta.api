using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoWhatta.API.Product.Chat
{
    /// <summary>
    /// The chat assistant of a product (see <see cref="ChatService"/>). Off unless Chat:Enabled; a product shows it only when its metadata turns it on.
    /// The writes the assistant makes are not made here: they go through the guarded endpoints with the person's own token.
    /// </summary>
    [ApiController]
    [Authorize]
    [Route("api/product/chat")]
    public sealed class ChatController(IServiceProvider services) : ControllerBase
    {
        /// <summary>Whether to show the assistant to this person, and its name, welcome text and suggestions (from the product's metadata).</summary>
        [HttpGet("config")]
        public async Task<ActionResult<ChatConfig>> Config(CancellationToken ct) =>
            Chat() is { } chat ? await chat.GetConfigAsync(User, ct) : NotFound();

        /// <summary>One message of the conversation. The browser sends the earlier messages back each time (text only).</summary>
        [HttpPost("message")]
        public async Task<ActionResult<ChatReply>> Message([FromBody] ChatRequest request, CancellationToken ct) =>
            Chat() is { } chat ? await chat.MessageAsync(User, request, ct) : NotFound();

        /// <summary>The person pressed Confirm on a prepared change.</summary>
        [HttpPost("confirm")]
        public async Task<ActionResult<ChatConfirmReply>> Confirm([FromBody] ChatConfirmRequest request, CancellationToken ct) =>
            Chat() is { } chat ? await chat.ConfirmAsync(User, request, ct) : NotFound();

        // The services exist only when Chat:Enabled; otherwise the endpoints do not exist (404).
        private ChatService? Chat() => services.GetService<ChatService>();
    }
}

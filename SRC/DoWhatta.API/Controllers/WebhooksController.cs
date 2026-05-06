using MediatR;
using Microsoft.AspNetCore.Mvc;
using DoWhatta.Platform.DTO.Features.Webhookss.Models;
using DoWhatta.API.Features.Webhookss.Command;
using DoWhatta.API.Features.Webhookss.Query;

namespace DoWhatta.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class WebhooksController(IMediator mediator) : ControllerBase
    {
        [HttpGet("GetAll")]
        public async Task<List<WebhooksResponse>> GetAll() =>
            await mediator.Send(new FindAllWebhooksQuery());

        [HttpPost]
        public async Task<WebhooksResponse> Create([FromBody] AddWebhooksRequest request) =>
            await mediator.Send(new AddWebhooksCommand(request));

        [HttpPut("{id}")]
        public async Task<WebhooksResponse> Update(int id, [FromBody] AddWebhooksRequest request)
        {
            request.Id = id;
            return await mediator.Send(new UpdateWebhooksCommand(request));
        }

        [HttpDelete("{id}")]
        public async Task<long> Delete(long id) =>
            await mediator.Send(new DeleteWebhooksCommand(id));

        [HttpPost("Webhooks/bulk")]
        public async Task<ActionResult<BulkAddWebhooksRequest >> CreateWebhookss([FromBody] BulkAddWebhooksRequest Webhooksrequests)
        {
            var result = await mediator.Send(new BulkAddWebhooksCommand(Webhooksrequests));
            return Ok(result);
        }
    }
}
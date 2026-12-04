using DoWhatta.API.Product.Apps.Konnet.Features.Events.Command;
using DoWhatta.API.Product.Apps.Konnet.Features.Events.Query;
using DoWhatta.Platform.DTO.Features.Events.Models;
using DoWhatta.Platform.Entities;
using MediatR;
using Microsoft.AspNetCore.Mvc;

using Microsoft.AspNetCore.Authorization;

[Authorize]
[Route("api/product/[controller]")]
    [ApiController]
    public class EventController(IMediator mediator) : ControllerBase
    {
        [HttpGet("GetAll")]
        public async Task<List<EventResponse>> GetAll() =>
            await mediator.Send(new FindAllEventQuery());

        [HttpPost]
        public async Task<EventResponse> Create([FromBody] AddEventRequest request) =>
            await mediator.Send(new AddEventCommand(request));

        [HttpPut("{id}")]
        public async Task<EventResponse> Update(int id, [FromBody] AddEventRequest request)
        {
            request.Id = id;
            return await mediator.Send(new UpdateEventCommand(request));
        }

        [HttpDelete("{id}")]
        public async Task<long> Delete(long id) =>
            await mediator.Send(new DeleteEventCommand(id));

        [HttpPost("Event/bulk")]
        public async Task<ActionResult<List<Event>>> CreateEvents([FromBody] List<AddEventRequest> requests)
        {
            var result = await mediator.Send(new BulkAddEventsCommnd(requests));
            return Ok(result);
        }
}
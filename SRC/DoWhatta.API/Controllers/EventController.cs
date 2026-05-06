    using MediatR;
    using Microsoft.AspNetCore.Mvc;
    using DoWhatta.Platform.DTO.Features.Events.Models;
    using DoWhatta.API.Features.Events.Command;
    using DoWhatta.API.Features.Events.Query;
using DoWhatta.API.Features.MetaModel.Command;
using DoWhatta.Platform.DTO.Features.MetaModel.Models;
using DoWhatta.Platform.DTO.Features.MetaModel;
using DoWhatta.Platform.Entities;

[Route("api/Product/[controller]")]
    [ApiController]
    public class EventController(IMediator mediator) : ControllerBase
    {
        [HttpGet("GetAll")]
        public async Task<List<EventResponse>> GetAll() =>
            await mediator.Send(new FindAllEventQuery());

        [HttpPost]
        public async Task<EventResponse> Create([FromBody] AddEventRequest request) =>
            await mediator.Send(new AddEventCommand(request));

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
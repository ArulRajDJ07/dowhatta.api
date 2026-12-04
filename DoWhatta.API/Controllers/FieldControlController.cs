    using MediatR;
    using Microsoft.AspNetCore.Mvc;
    using DoWhatta.Platform.DTO.Features.FieldControls.Models;
    using DoWhatta.API.Features.FieldControls.Command;
    using DoWhatta.API.Features.FieldControls.Query;

    [Route("api/[controller]")]
    [ApiController]
    public class FieldControlController(IMediator mediator) : ControllerBase
    {
        [HttpGet("GetAll")]
        public async Task<List<FieldControlResponse>> GetAll() =>
            await mediator.Send(new FindAllFieldControlQuery());

        [HttpPost]
        public async Task<FieldControlResponse> Create([FromBody] AddFieldControlRequest request) =>
            await mediator.Send(new AddFieldControlCommand(request));

        [HttpDelete("{id}")]
        public async Task<long> Delete(long id) =>
            await mediator.Send(new DeleteFieldControlCommand(id));

        [HttpPost("FieldControl/bulk")]
        public async Task<ActionResult<BulkAddFieldControlRequest >> CreateFieldControls([FromBody] BulkAddFieldControlRequest FieldControlrequests)
        {
            var result = await mediator.Send(new BulkAddFieldControlCommand(FieldControlrequests));
            return Ok(result);
        }
    }
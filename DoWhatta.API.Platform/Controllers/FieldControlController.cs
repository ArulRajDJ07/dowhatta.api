    using DoWhatta.API.Features.FieldControls.Command;
    using DoWhatta.API.Features.FieldControls.Query;
    using DoWhatta.Platform.DTO.Features.FieldControls.Models;
    using MediatR;
using Microsoft.AspNetCore.Authorization;
    using Microsoft.AspNetCore.Mvc;

    [Route("api/platform/[controller]")]
    [ApiController]
    [Authorize(Policy = DoWhatta.API.Security.StudioBuilderPolicy.Name)]
    public class FieldControlController(IMediator mediator) : ControllerBase
    {
        [HttpGet("GetAll")]
        public async Task<List<FieldControlResponse>> GetAll() =>
            await mediator.Send(new FindAllFieldControlQuery());

        [HttpPost]
        public async Task<FieldControlResponse> Create([FromBody] AddFieldControlRequest request) =>
            await mediator.Send(new AddFieldControlCommand(request));

        [HttpPut("{id}")]
        public async Task<FieldControlResponse> Update(int id, [FromBody] AddFieldControlRequest request)
        {
            request.Id = id;
            return await mediator.Send(new UpdateFieldControlCommand(request));
        }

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
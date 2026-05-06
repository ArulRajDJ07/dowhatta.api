    using MediatR;
    using Microsoft.AspNetCore.Mvc;
    using DoWhatta.Platform.DTO.Features.WorkflowHistorys.Models;
    using DoWhatta.API.Features.WorkflowHistorys.Command;
    using DoWhatta.API.Features.WorkflowHistorys.Query;

    [Route("api/[controller]")]
    [ApiController]
    public class WorkflowHistoryController(IMediator mediator) : ControllerBase
    {
        [HttpGet("GetAll")]
        public async Task<List<WorkflowHistoryResponse>> GetAll() =>
            await mediator.Send(new FindAllWorkflowHistoryQuery());

        [HttpPost]
        public async Task<WorkflowHistoryResponse> Create([FromBody] AddWorkflowHistoryRequest request) =>
            await mediator.Send(new AddWorkflowHistoryCommand(request));

        [HttpDelete("{id}")]
        public async Task<long> Delete(long id) =>
            await mediator.Send(new DeleteWorkflowHistoryCommand(id));

        [HttpPost("WorkflowHistory/bulk")]
        public async Task<ActionResult<BulkAddWorkflowHistoryRequest >> CreateWorkflowHistorys([FromBody] BulkAddWorkflowHistoryRequest WorkflowHistoryrequests)
        {
            var result = await mediator.Send(new BulkAddWorkflowHistoryCommand(WorkflowHistoryrequests));
            return Ok(result);
        }
    }
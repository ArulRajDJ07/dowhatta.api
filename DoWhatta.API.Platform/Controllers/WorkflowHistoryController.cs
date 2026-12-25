using DoWhatta.API.Features.WorkflowHistorys.Command;
using DoWhatta.API.Features.WorkflowHistorys.Query;
using DoWhatta.Platform.DTO.Features.WorkflowHistorys.Models;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[Route("api/platform/[controller]")]
[ApiController]
[Authorize(Policy = DoWhatta.API.Security.StudioBuilderPolicy.Name)]
public class WorkflowHistoryController(IMediator mediator) : ControllerBase
{
    [HttpGet("GetAll")]
    public async Task<List<WorkflowHistoryResponse>> GetAll() =>
        await mediator.Send(new FindAllWorkflowHistoryQuery());

    [HttpPost]
    public async Task<WorkflowHistoryResponse> Create([FromBody] AddWorkflowHistoryRequest request) =>
        await mediator.Send(new AddWorkflowHistoryCommand(request));

    [HttpPut("{id}")]
    public async Task<WorkflowHistoryResponse> Update(int id, [FromBody] AddWorkflowHistoryRequest request)
    {
        request.Id = id;
        return await mediator.Send(new UpdateWorkflowHistoryCommand(request));
    }

    [HttpDelete("{id}")]
    public async Task<long> Delete(long id) =>
        await mediator.Send(new DeleteWorkflowHistoryCommand(id));

    [HttpPost("WorkflowHistory/bulk")]
    public async Task<ActionResult<BulkAddWorkflowHistoryRequest>> CreateWorkflowHistorys([FromBody] BulkAddWorkflowHistoryRequest WorkflowHistoryrequests)
    {
        var result = await mediator.Send(new BulkAddWorkflowHistoryCommand(WorkflowHistoryrequests));
        return Ok(result);
    }
}
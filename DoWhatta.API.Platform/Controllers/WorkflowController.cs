using DoWhatta.API.Features.Workflows.Command;
using DoWhatta.API.Features.Workflows.Query;
using DoWhatta.Platform.DTO.Features.Workflows.Models;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[Route("api/platform/[controller]")]
[ApiController]
[Authorize(Policy = DoWhatta.API.Security.StudioBuilderPolicy.Name)]
public class WorkflowController(IMediator mediator) : ControllerBase
{
    [HttpGet("GetAll")]
    public async Task<List<WorkflowResponse>> GetAll() =>
        await mediator.Send(new FindAllWorkflowQuery());

    [HttpPost]
    public async Task<WorkflowResponse> Create([FromBody] AddWorkflowRequest request) =>
        await mediator.Send(new AddWorkflowCommand(request));

    [HttpPut("{id}")]
    public async Task<WorkflowResponse> Update(int id, [FromBody] AddWorkflowRequest request)
    {
        request.Id = id;
        return await mediator.Send(new UpdateWorkflowCommand(request));
    }

    [HttpDelete("{id}")]
    public async Task<long> Delete(long id) =>
        await mediator.Send(new DeleteWorkflowCommand(id));

    [HttpPost("Workflow/bulk")]
    public async Task<ActionResult<BulkAddWorkflowRequest>> CreateWorkflows([FromBody] BulkAddWorkflowRequest Workflowrequests)
    {
        var result = await mediator.Send(new BulkAddWorkflowCommand(Workflowrequests));
        return Ok(result);
    }
}
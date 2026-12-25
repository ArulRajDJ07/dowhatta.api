    using DoWhatta.API.Features.WorkflowSteps.Command;
    using DoWhatta.API.Features.WorkflowSteps.Query;
    using DoWhatta.Platform.DTO.Features.WorkflowSteps.Models;
    using MediatR;
using Microsoft.AspNetCore.Authorization;
    using Microsoft.AspNetCore.Mvc;

    [Route("api/platform/[controller]")]
    [ApiController]
    [Authorize(Policy = DoWhatta.API.Security.StudioBuilderPolicy.Name)]
    public class WorkflowStepController(IMediator mediator) : ControllerBase
    {
        [HttpGet("GetAll")]
        public async Task<List<WorkflowStepResponse>> GetAll() =>
            await mediator.Send(new FindAllWorkflowStepQuery());

        [HttpPost]
        public async Task<WorkflowStepResponse> Create([FromBody] AddWorkflowStepRequest request) =>
            await mediator.Send(new AddWorkflowStepCommand(request));

        [HttpPut("{id}")]
        public async Task<WorkflowStepResponse> Update(int id, [FromBody] AddWorkflowStepRequest request)
        {
            request.Id = id;
            return await mediator.Send(new UpdateWorkflowStepCommand(request));
        }

        [HttpDelete("{id}")]
        public async Task<long> Delete(long id) =>
            await mediator.Send(new DeleteWorkflowStepCommand(id));

        [HttpPost("WorkflowStep/bulk")]
        public async Task<ActionResult<BulkAddWorkflowStepRequest >> CreateWorkflowSteps([FromBody] BulkAddWorkflowStepRequest WorkflowSteprequests)
        {
            var result = await mediator.Send(new BulkAddWorkflowStepCommand(WorkflowSteprequests));
            return Ok(result);
        }
    }
    using MediatR;
    using Microsoft.AspNetCore.Mvc;
    using DoWhatta.Platform.DTO.Features.WorkflowSteps.Models;
    using DoWhatta.API.Features.WorkflowSteps.Command;
    using DoWhatta.API.Features.WorkflowSteps.Query;

    [Route("api/[controller]")]
    [ApiController]
    public class WorkflowStepController(IMediator mediator) : ControllerBase
    {
        [HttpGet("GetAll")]
        public async Task<List<WorkflowStepResponse>> GetAll() =>
            await mediator.Send(new FindAllWorkflowStepQuery());

        [HttpPost]
        public async Task<WorkflowStepResponse> Create([FromBody] AddWorkflowStepRequest request) =>
            await mediator.Send(new AddWorkflowStepCommand(request));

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
    using MediatR;
    using Microsoft.AspNetCore.Mvc;
    using DoWhatta.Platform.DTO.Features.Maintenances.Models;
    using DoWhatta.API.Features.Maintenances.Command;
    using DoWhatta.API.Features.Maintenances.Query;

    [Route("api/[controller]")]
    [ApiController]
    public class MaintenanceController(IMediator mediator) : ControllerBase
    {
        [HttpGet("GetAll")]
        public async Task<List<MaintenanceResponse>> GetAll() =>
            await mediator.Send(new FindAllMaintenanceQuery());

        [HttpPost]
        public async Task<MaintenanceResponse> Create([FromBody] AddMaintenanceRequest request) =>
            await mediator.Send(new AddMaintenanceCommand(request));

        [HttpDelete("{id}")]
        public async Task<long> Delete(long id) =>
            await mediator.Send(new DeleteMaintenanceCommand(id));

        [HttpPost("Maintenance/bulk")]
        public async Task<ActionResult<BulkAddMaintenanceRequest >> CreateMaintenances([FromBody] BulkAddMaintenanceRequest Maintenancerequests)
        {
            var result = await mediator.Send(new BulkAddMaintenanceCommand(Maintenancerequests));
            return Ok(result);
        }
    }
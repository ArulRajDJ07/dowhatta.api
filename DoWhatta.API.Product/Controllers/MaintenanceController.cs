using DoWhatta.API.Product.Apps.Konnet.Features.Maintenances.Command;
using DoWhatta.API.Product.Apps.Konnet.Features.Maintenances.Query;
using DoWhatta.Platform.DTO.Features.Maintenances.Models;
using MediatR;
using Microsoft.AspNetCore.Mvc;

using Microsoft.AspNetCore.Authorization;

[Authorize]
[Route("api/product/[controller]")]
    [ApiController]
    public class MaintenanceController(IMediator mediator) : ControllerBase
    {
        [HttpGet("GetAll")]
        public async Task<List<MaintenanceResponse>> GetAll() =>
            await mediator.Send(new FindAllMaintenanceQuery());

        [HttpPost]
        public async Task<MaintenanceResponse> Create([FromBody] AddMaintenanceRequest request) =>
            await mediator.Send(new AddMaintenanceCommand(request));

        [HttpPut("{id}")]
        public async Task<MaintenanceResponse> Update(int id, [FromBody] AddMaintenanceRequest request)
        {
            request.Id = id;
            return await mediator.Send(new UpdateMaintenanceCommand(request));
        }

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
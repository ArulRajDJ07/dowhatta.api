    using MediatR;
    using Microsoft.AspNetCore.Mvc;
    using DoWhatta.Platform.DTO.Features.EntityMasters.Models;
    using DoWhatta.API.Features.EntityMasters.Command;
    using DoWhatta.API.Features.EntityMasters.Query;

    [Route("api/[controller]")]
    [ApiController]
    public class EntityMasterController(IMediator mediator) : ControllerBase
    {
        [HttpGet("GetAll")]
        public async Task<List<EntityMasterResponse>> GetAll() =>
            await mediator.Send(new FindAllEntityMasterQuery());

        [HttpPost]
        public async Task<EntityMasterResponse> Create([FromBody] AddEntityMasterRequest request) =>
            await mediator.Send(new AddEntityMasterCommand(request));

        [HttpDelete("{id}")]
        public async Task<long> Delete(long id) =>
            await mediator.Send(new DeleteEntityMasterCommand(id));

        [HttpPost("EntityMaster/bulk")]
        public async Task<ActionResult<BulkAddEntityMasterRequest >> CreateEntityMasters([FromBody] BulkAddEntityMasterRequest EntityMasterrequests)
        {
            var result = await mediator.Send(new BulkAddEntityMasterCommand(EntityMasterrequests));
            return Ok(result);
        }
    }
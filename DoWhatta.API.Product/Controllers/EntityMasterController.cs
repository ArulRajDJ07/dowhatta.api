using DoWhatta.API.Product.Apps.Konnet.Features.EntityMasters.Command;
using DoWhatta.API.Product.Apps.Konnet.Features.EntityMasters.Query;
using DoWhatta.Platform.DTO.Features.EntityMasters.Models;
using MediatR;
using Microsoft.AspNetCore.Mvc;

using Microsoft.AspNetCore.Authorization;

[Authorize]
[Route("api/product/[controller]")]
    [ApiController]
    public class EntityMasterController(IMediator mediator) : ControllerBase
    {
        [HttpGet("GetAll")]
        public async Task<List<EntityMasterResponse>> GetAll() =>
            await mediator.Send(new FindAllEntityMasterQuery());

        [HttpPost]
        public async Task<EntityMasterResponse> Create([FromBody] AddEntityMasterRequest request) =>
            await mediator.Send(new AddEntityMasterCommand(request));

        [HttpPut("{id}")]
        public async Task<EntityMasterResponse> Update(int id, [FromBody] AddEntityMasterRequest request)
        {
            request.Id = id;
            return await mediator.Send(new UpdateEntityMasterCommand(request));
        }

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
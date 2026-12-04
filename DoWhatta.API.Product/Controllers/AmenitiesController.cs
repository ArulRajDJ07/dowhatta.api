using DoWhatta.API.Product.Apps.Konnet.Features.Amenitiess.Command;
using DoWhatta.API.Product.Apps.Konnet.Features.Amenitiess.Query;
using DoWhatta.Platform.DTO.Features.Amenitiess.Models;
using MediatR;
using Microsoft.AspNetCore.Mvc;

using Microsoft.AspNetCore.Authorization;

[Authorize]
[Route("api/product/[controller]")]
    [ApiController]
    public class AmenitiesController(IMediator mediator) : ControllerBase
    {
        [HttpGet("GetAll")]
        public async Task<List<AmenitiesResponse>> GetAll() =>
            await mediator.Send(new FindAllAmenitiesQuery());

        [HttpPost]
        public async Task<AmenitiesResponse> Create([FromBody] AddAmenitiesRequest request) =>
            await mediator.Send(new AddAmenitiesCommand(request));

        [HttpPut("{id}")]
        public async Task<AmenitiesResponse> Update(int id, [FromBody] AddAmenitiesRequest request)
        {
            request.Id = id;
            return await mediator.Send(new UpdateAmenitiesCommand(request));
        }

        [HttpDelete("{id}")]
        public async Task<long> Delete(long id) =>
            await mediator.Send(new DeleteAmenitiesCommand(id));

        [HttpPost("Amenities/bulk")]
        public async Task<ActionResult<BulkAddAmenitiesRequest >> CreateAmenitiess([FromBody] BulkAddAmenitiesRequest Amenitiesrequests)
        {
            var result = await mediator.Send(new BulkAddAmenitiesCommand(Amenitiesrequests));
            return Ok(result);
        }
    }
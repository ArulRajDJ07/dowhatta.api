using DoWhatta.API.Product.Apps.Konnet.Features.ApartmentAvailabilities;
using DoWhatta.Platform.DTO.Features.ApartmentAvailabilities.Models;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoWhatta.API.Product.Controllers.Konnet
{
    [Authorize]
    [Route("api/product/[controller]")]
    [ApiController]
    public class ApartmentAvailabilityController(IMediator mediator) : ControllerBase
    {
        [HttpGet("GetAll")]
        public async Task<List<ApartmentAvailabilityResponse>> GetAll() =>
            await mediator.Send(new FindAllApartmentAvailabilityQuery());

        [HttpPost]
        public async Task<ApartmentAvailabilityResponse> Create([FromBody] AddApartmentAvailabilityRequest request) =>
            await mediator.Send(new AddApartmentAvailabilityCommand(request));

        [HttpPut("{id}")]
        public async Task<ApartmentAvailabilityResponse> Update(int id, [FromBody] AddApartmentAvailabilityRequest request)
        {
            request.Id = id;
            return await mediator.Send(new UpdateApartmentAvailabilityCommand(request));
        }
    }
}

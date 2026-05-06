using DoWhatta.API.Product.Apps.Konnet.Features.Apartmentss.Command;
using DoWhatta.API.Product.Apps.Konnet.Features.Apartmentss.Query;
using DoWhatta.Platform.DTO.Features.Apartmentss.Models;
using MediatR;
using Microsoft.AspNetCore.Mvc;

using Microsoft.AspNetCore.Authorization;

[Authorize]
[Route("api/product/[controller]")]
    [ApiController]
    public class ApartmentsController(IMediator mediator) : ControllerBase
    {
        [HttpGet("GetAll")]
        public async Task<List<ApartmentsResponse>> GetAll() =>
            await mediator.Send(new FindAllApartmentsQuery());

        [HttpPost]
        public async Task<ApartmentsResponse> Create([FromBody] AddApartmentsRequest request) =>
            await mediator.Send(new AddApartmentsCommand(request));

        [HttpPut("{id}")]
        public async Task<ApartmentsResponse> Update(int id, [FromBody] AddApartmentsRequest request)
        {
            request.Id = id;
            return await mediator.Send(new UpdateApartmentsCommand(request));
        }

        [HttpDelete("{id}")]
        public async Task<long> Delete(long id) =>
            await mediator.Send(new DeleteApartmentsCommand(id));
    }
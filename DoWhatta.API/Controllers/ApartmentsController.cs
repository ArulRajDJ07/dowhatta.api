    using MediatR;
    using Microsoft.AspNetCore.Mvc;
    using DoWhatta.Platform.DTO.Features.Apartmentss.Models;
    using DoWhatta.API.Features.Apartmentss.Command;
    using DoWhatta.API.Features.Apartmentss.Query;

    [Route("api/Product/[controller]")]
    [ApiController]
    public class ApartmentsController(IMediator mediator) : ControllerBase
    {
        [HttpGet("GetAll")]
        public async Task<List<ApartmentsResponse>> GetAll() =>
            await mediator.Send(new FindAllApartmentsQuery());

        [HttpPost]
        public async Task<ApartmentsResponse> Create([FromBody] AddApartmentsRequest request) =>
            await mediator.Send(new AddApartmentsCommand(request));

        [HttpDelete("{id}")]
        public async Task<long> Delete(long id) =>
            await mediator.Send(new DeleteApartmentsCommand(id));
    }
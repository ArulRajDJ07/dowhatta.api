    using MediatR;
    using Microsoft.AspNetCore.Mvc;
    using DoWhatta.Platform.DTO.Features.FieldPartners.Models;
    using DoWhatta.API.Features.FieldPartners.Command;
    using DoWhatta.API.Features.FieldPartners.Query;

    [Route("api/Product/[controller]")]
    [ApiController]
    public class FieldPartnerController(IMediator mediator) : ControllerBase
    {
        [HttpGet("GetAll")]
        public async Task<List<FieldPartnerResponse>> GetAll() =>
            await mediator.Send(new FindAllFieldPartnerQuery());

        [HttpPost]
        public async Task<FieldPartnerResponse> Create([FromBody] AddFieldPartnerRequest request) =>
            await mediator.Send(new AddFieldPartnerCommand(request));

        [HttpDelete("{id}")]
        public async Task<long> Delete(long id) =>
            await mediator.Send(new DeleteFieldPartnerCommand(id));
    }
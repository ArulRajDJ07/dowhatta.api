using DoWhatta.API.Product.Apps.Konnet.Features.FieldPartners.Command;
using DoWhatta.API.Product.Apps.Konnet.Features.FieldPartners.Query;
using DoWhatta.Platform.DTO.Features.FieldPartners.Models;
using MediatR;
using Microsoft.AspNetCore.Mvc;

using Microsoft.AspNetCore.Authorization;

[Authorize]
[Route("api/product/[controller]")]
    [ApiController]
    public class FieldPartnerController(IMediator mediator) : ControllerBase
    {
        [HttpGet("GetAll")]
        public async Task<List<FieldPartnerResponse>> GetAll() =>
            await mediator.Send(new FindAllFieldPartnerQuery());

        [HttpPost]
        public async Task<FieldPartnerResponse> Create([FromBody] AddFieldPartnerRequest request) =>
            await mediator.Send(new AddFieldPartnerCommand(request));

        [HttpPut("{id}")]
        public async Task<FieldPartnerResponse> Update(int id, [FromBody] AddFieldPartnerRequest request)
        {
            request.Id = id;
            return await mediator.Send(new UpdateFieldPartnerCommand(request));
        }

        [HttpDelete("{id}")]
        public async Task<long> Delete(long id) =>
            await mediator.Send(new DeleteFieldPartnerCommand(id));
    }
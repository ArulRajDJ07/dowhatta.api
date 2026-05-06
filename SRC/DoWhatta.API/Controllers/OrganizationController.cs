using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using DoWhatta.Platform.DTO.Features.Organizations.Models;
using DoWhatta.API.Features.Organizations.Command;
using DoWhatta.API.Features.Organizations.Query;


namespace DoWhatta.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class OrganizationController(IMediator mediator) : ControllerBase
    {
        [HttpGet("GetAll")]
        public async Task<List<OrganizationResponse>> GetAll()
        {
            return await mediator.Send(new FindAllOrganizationQuery());
        }

        [HttpPost]
        public async Task<OrganizationResponse> Create([FromBody] AddOrganizationRequest request)
        {
            return await mediator.Send(new AddOrganizationCommand(request));
        }

        [HttpDelete("{id}")]
        public async Task<long> Delete(long id)
        {
            return await mediator.Send(new DeleteOrganizationCommand(id));
        }
    }
}


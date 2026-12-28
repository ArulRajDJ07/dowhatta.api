using DoWhatta.API.Features.Organizations.Command;
using DoWhatta.API.Features.Organizations.Query;
using DoWhatta.Platform.DTO.Features.Organizations.Models;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;


namespace DoWhatta.API.Controllers
{
    [Route("api/platform/[controller]")]
    [ApiController]
    [Authorize(Policy = DoWhatta.API.Security.StudioBuilderPolicy.Name)]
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

        [HttpPut("{id}")]
        public async Task<OrganizationResponse> Update(int id, [FromBody] AddOrganizationRequest request)
        {
            request.Id = id;
            return await mediator.Send(new UpdateOrganizationCommand(request));
        }

        [HttpDelete("{id}")]
        public async Task<long> Delete(long id)
        {
            return await mediator.Send(new DeleteOrganizationCommand(id));
        }
    }
}


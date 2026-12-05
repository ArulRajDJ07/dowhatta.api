using DoWhatta.API.Product.Apps.Konnet.Features.PartnerTasks;
using DoWhatta.Platform.DTO.Features.PartnerTasks.Models;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoWhatta.API.Product.Controllers.Konnet
{
    [Authorize]
    [Route("api/product/[controller]")]
    [ApiController]
    public class PartnerTaskController(IMediator mediator) : ControllerBase
    {
        [HttpGet("GetAll")]
        public async Task<List<PartnerTaskResponse>> GetAll() =>
            await mediator.Send(new FindAllPartnerTaskQuery());

        [HttpPost]
        public async Task<PartnerTaskResponse> Create([FromBody] AddPartnerTaskRequest request) =>
            await mediator.Send(new AddPartnerTaskCommand(request));

        [HttpPut("{id}")]
        public async Task<PartnerTaskResponse> Update(int id, [FromBody] AddPartnerTaskRequest request)
        {
            request.Id = id;
            return await mediator.Send(new UpdatePartnerTaskCommand(request));
        }
    }
}

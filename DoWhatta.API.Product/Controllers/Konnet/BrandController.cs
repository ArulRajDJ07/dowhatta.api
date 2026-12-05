using DoWhatta.API.Product.Apps.Konnet.Features.Brands;
using DoWhatta.Platform.DTO.Features.Brands.Models;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoWhatta.API.Product.Controllers.Konnet
{
    [Authorize]
    [Route("api/product/[controller]")]
    [ApiController]
    public class BrandController(IMediator mediator) : ControllerBase
    {
        [HttpGet("GetAll")]
        public async Task<List<BrandResponse>> GetAll() =>
            await mediator.Send(new FindAllBrandQuery());

        [HttpPost]
        public async Task<BrandResponse> Create([FromBody] AddBrandRequest request) =>
            await mediator.Send(new AddBrandCommand(request));

        [HttpPut("{id}")]
        public async Task<BrandResponse> Update(int id, [FromBody] AddBrandRequest request)
        {
            request.Id = id;
            return await mediator.Send(new UpdateBrandCommand(request));
        }
    }
}

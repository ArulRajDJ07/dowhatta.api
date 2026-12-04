using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using DoWhatta.Platform.DTO.Features.Products.Models;
using DoWhatta.API.Features.Products.Command;
using DoWhatta.API.Features.Products.Query;


namespace DoWhatta.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ProductController(IMediator mediator) : ControllerBase
    {
        [HttpGet("GetAll")]
        public async Task<List<ProductResponse>> GetAllProducts()
        {
            var result = await mediator.Send(new FindAllProductQuery());
            return result;
        }

        [HttpGet("{id}/org")]
        public async Task<List<ProductResponse>> GetAllProductsByOrg(int id)
        {
            var result = await mediator.Send(new FindAllProductByOrgQuery(id));
            return result;
        }

        [HttpPost()]
        public async Task<ProductResponse> CreateProduct([FromBody] AddProductRequest addProductRequest)
        {
            return await mediator.Send(new AddProductCommand(addProductRequest));
        }

        [HttpDelete("{id}")]
        public async Task<long> DeleteEntity(long id)
        {
            return await mediator.Send(new DeleteProductCommand(id));
        }
    }
}

using DoWhatta.API.Features.ProductFeatures.Query;
using DoWhatta.API.Features.Products.Command;
using DoWhatta.API.Features.Products.Query;
using DoWhatta.Platform.DTO.Common;
using DoWhatta.Platform.DTO.Features.ProductFeatures.Models;
using DoWhatta.Platform.DTO.Features.Products.Models;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;


namespace DoWhatta.API.Controllers
{
    [Route("api/platform/[controller]")]
    [ApiController]
    [Authorize(Policy = DoWhatta.API.Security.StudioBuilderPolicy.Name)]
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

        [HttpGet("{organizationId}/Feature/{ProductId?}")]
        public async Task<ProductResponse> GetAllProductsFeatureById(int organizationId, int? ProductId)
        {
            var result = await mediator.Send(new FindProductByIDQuery(organizationId, ProductId));
            return result;
        }

        [HttpPost()]
        public async Task<ProductResponse> CreateProduct([FromBody] AddProductRequest addProductRequest)
        {
            return await mediator.Send(new AddProductCommand(addProductRequest));
        }

        [HttpPost("{id}")]
        public async Task<ProductResponse> UpdateProduct(int id, [FromBody] AddProductRequest addProductRequest)
        {
            addProductRequest.Id = id;
            return await mediator.Send(new UpdateProductCommand(addProductRequest));
        }

        [HttpDelete("{id}")]
        public async Task<long> DeleteEntity(long id)
        {
            return await mediator.Send(new DeleteProductCommand(id));
        }

        [HttpPost("{id}/workflow-json")]
        public async Task<ProductResponse> UpdateProductWorkflowJson(int id, [FromBody] UpdateWorkflowJsonRequest request)
        {
            request.Id = id;
            return await mediator.Send(new UpdateProductWorkflowJsonCommand(request));
        }
    }
}

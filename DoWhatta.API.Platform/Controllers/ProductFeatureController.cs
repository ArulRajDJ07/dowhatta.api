using DoWhatta.API.Features.ProductFeatures.Command;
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
    public class ProductFeatureController(IMediator mediator) : ControllerBase
    {
        [HttpGet("GetAllProductFeature")]
        public async Task<List<ProductFeatureResponse>> GetAllProductsFeature()
        {
            var result = await mediator.Send(new FindAllProductFeaturesQuery());
            return result;
        }

        [HttpGet("{ProductId}/Feature")]
        public async Task<List<ProductFeatureResponse>> GetFeatureByProductID(int ProductId)
        {
            var result = await mediator.Send(new FindAllProductFeaturesByProductQuery(ProductId));
            return result;
        }

        [HttpGet("{ProductId}/Feature/{FeatureID?}")]
        public async Task<ProductFeatureResponse> GetAllProductsFeatureById(int ProductId, int? FeatureID)
        {
            var result = await mediator.Send(new FindProductFeatureByIDQuery(ProductId, FeatureID));
            return result;
        }


        [HttpPost()]
        public async Task<ProductFeatureResponse> CreateProductFeature([FromBody] AddProductFeatureRequest addProductFeatureRequest)
        {
            return await mediator.Send(new AddProductFeatureCommand(addProductFeatureRequest));
        }

        [HttpPost("{id}")]
        public async Task<ProductFeatureResponse> UpdateProductFeature(int id,[FromBody] AddProductFeatureRequest addProductFeatureRequest)
        {
            addProductFeatureRequest.Id = id;
            return await mediator.Send(new UpdateProductFeatureCommand(addProductFeatureRequest));
        }

        [HttpDelete("{id}")]
        public async Task<long> DeleteEntity(int id)
        {
            return await mediator.Send(new DeleteProductFeatureCommand(id));
        }

        [HttpPost("{id}/workflow-json")]
        public async Task<ProductFeatureResponse> UpdateProductFeatureWorkflowJson(int id, [FromBody] UpdateWorkflowJsonRequest request)
        {
            request.Id = id;
            return await mediator.Send(new UpdateProductFeatureWorkflowJsonCommand(request));
        }
    }
}

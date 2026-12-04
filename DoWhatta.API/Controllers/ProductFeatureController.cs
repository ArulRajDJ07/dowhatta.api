using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using DoWhatta.Platform.DTO.Features.ProductFeatures.Models;
using DoWhatta.API.Features.ProductFeatures.Command;
using DoWhatta.API.Features.ProductFeatures.Query;
using DoWhatta.API.Features.Products.Command;
using DoWhatta.API.Features.Products.Query;
using DoWhatta.Platform.DTO.Features.Products.Models;


namespace DoWhatta.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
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

        [HttpDelete("{id}")]
        public async Task<long> DeleteEntity(long id)
        {
            return await mediator.Send(new DeleteProductFeatureCommand(id));
        }
    }
}

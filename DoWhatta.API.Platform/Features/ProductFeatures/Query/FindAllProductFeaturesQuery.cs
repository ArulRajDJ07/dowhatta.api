using DoWhatta.Platform.Data.Mediator.Queries;
using DoWhatta.Platform.DTO.Features.ProductFeatures.Models;
using DoWhatta.Platform.DTO.Features.Products.Models;
using MediatR;

namespace DoWhatta.API.Features.ProductFeatures.Query
{
    public record FindAllProductFeaturesByProductQuery(int ProductID) : IRequest<List<ProductFeatureResponse>>;
    public record FindAllProductFeaturesQuery : BaseFindAllQuery<ProductFeatureResponse>;

}

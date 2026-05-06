using DoWhatta.Platform.Data.Mediator.Queries;
using DoWhatta.Platform.DTO.Features.FeaturePage.Models;
using DoWhatta.Platform.DTO.Features.ProductFeatures.Models;
using MediatR;

namespace DoWhatta.API.Features.FeaturePages.Query
{
    public record FindAllFeaturePageQuery : BaseFindAllQuery<FeaturePageResponse>;

    public record FindAllFeaturePageByFeatureQuery(int FeatureId) : IRequest<List<FeaturePageResponse>>;
}
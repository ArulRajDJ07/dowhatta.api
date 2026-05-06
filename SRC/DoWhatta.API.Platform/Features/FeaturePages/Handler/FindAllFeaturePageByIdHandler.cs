using AutoMapper;
using DoWhatta.API.Data.Repositories;
using DoWhatta.API.Data.Repositories.Interface;
using DoWhatta.API.Features.FeaturePages.Query;
using DoWhatta.API.Features.ProductFeatures.Query;
using DoWhatta.API.Features.Products.Query;
using DoWhatta.Platform.DTO.Features.FeaturePage.Models;
using DoWhatta.Platform.DTO.Features.ProductFeatures.Models;
using DoWhatta.Platform.DTO.Features.Products.Models;
using MediatR;

namespace DoWhatta.API.Features.ProductFeatures.Handler
{
    public class FindAllFeaturePageByIDHandler(IMapper mapper, IFeaturePageRepository FeaturePageRepository) : IRequestHandler<FindFeaturePageByIDQuery, FeaturePageResponse>
    {
        public async Task<FeaturePageResponse> Handle(FindFeaturePageByIDQuery request, CancellationToken cancellationToken)
        {
            var FeaturePage =
                await FeaturePageRepository.FindByFeaturePageByID(request.FeaturePageId, request.FeatureId);

            return mapper.Map<FeaturePageResponse>(FeaturePage);
        }
    }

    public class FindAllFeaturePageByProductHandler(IMapper mapper, IFeaturePageRepository FeaturePageRepository) : IRequestHandler<FindAllFeaturePageByFeatureQuery, List<FeaturePageResponse>>
    {
        public async Task<List<FeaturePageResponse>> Handle(FindAllFeaturePageByFeatureQuery request, CancellationToken cancellationToken)
        {
            var FeaturePageLists =
                await FeaturePageRepository.GetallFeaturePages(request.FeatureId);

            return mapper.Map<List<FeaturePageResponse>>(FeaturePageLists);
        }
    }
}

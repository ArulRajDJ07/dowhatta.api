using AutoMapper;
using DoWhatta.API.Data.Repositories.Interface;
using DoWhatta.API.Features.ProductFeatures.Query;
using DoWhatta.API.Features.Products.Query;
using DoWhatta.Platform.DTO.Features.ProductFeatures.Models;
using DoWhatta.Platform.DTO.Features.Products.Models;
using MediatR;

namespace DoWhatta.API.Features.ProductFeatures.Handler
{
    public class FindAllProductFeaturesByIdHandler(IMapper mapper, IProductFeatureRepository ProductRepository) : IRequestHandler<FindProductFeatureByIDQuery, ProductFeatureResponse>
    {
        public async Task<ProductFeatureResponse> Handle(FindProductFeatureByIDQuery request, CancellationToken cancellationToken)
        {
            var ProductFeature =
                await ProductRepository.FindByProductFeatureByID(request.ProductID, request.ProductFeatureID);

            return mapper.Map<ProductFeatureResponse>(ProductFeature);
        }
    }

    public class FindAllProductFeaturesByProductHandler(IMapper mapper, IProductFeatureRepository ProductRepository) : IRequestHandler<FindAllProductFeaturesByProductQuery, List<ProductFeatureResponse>>
    {
        public async Task<List<ProductFeatureResponse>> Handle(FindAllProductFeaturesByProductQuery request, CancellationToken cancellationToken)
        {
            var ProductFeatureLists =
                await ProductRepository.GetallProductFeatures(request.ProductID);

            return mapper.Map<List<ProductFeatureResponse>>(ProductFeatureLists);
        }
    }
}

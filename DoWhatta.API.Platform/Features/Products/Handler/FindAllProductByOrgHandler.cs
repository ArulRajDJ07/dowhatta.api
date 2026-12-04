using AutoMapper;
using DoWhatta.API.Data.Repositories.Interface;
using DoWhatta.API.Features.ProductFeatures.Query;
using DoWhatta.API.Features.Products.Query;
using DoWhatta.Platform.DTO.Features.ProductFeatures.Models;
using DoWhatta.Platform.DTO.Features.Products.Models;
using MediatR;

namespace DoWhatta.API.Features.Products.Handler
{
    public class FindAllProductByOrgHandler(IMapper mapper, IProductRepository ProductRepository) : IRequestHandler<FindAllProductByOrgQuery, List<ProductResponse>>
    {
        public async Task<List<ProductResponse>> Handle(FindAllProductByOrgQuery request, CancellationToken cancellationToken)
        {
            var ProductLists =
                await ProductRepository.GetallProductByOrganization(request.OrganizationID);

            return mapper.Map<List<ProductResponse>>(ProductLists);
        }
    }


    public class FindAllProductByIdHandler(IMapper mapper, IProductRepository ProductRepository) : IRequestHandler<FindProductByIDQuery, ProductResponse>
    {
        public async Task<ProductResponse> Handle(FindProductByIDQuery request, CancellationToken cancellationToken)
        {
            var Product =
                await ProductRepository.FindByProductID(request.OrganizationID, request.ProductID);

            return mapper.Map<ProductResponse>(Product);
        }
    }
}

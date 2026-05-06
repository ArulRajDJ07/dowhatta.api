using AutoMapper;
using DoWhatta.API.Data.Repositories.Interface;
using DoWhatta.API.Features.Products.Query;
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
}

using AutoMapper;
using DoWhatta.API.Data.Repositories.Interface;
using DoWhatta.API.Features.PageFields.Command;
using DoWhatta.API.Features.ProductNavigations.Command;
using DoWhatta.API.Repositories.Interface;
using DoWhatta.Platform.Data.Mediator.Handlers;
using DoWhatta.Platform.DTO.Features.PageField;
using DoWhatta.Platform.DTO.Features.PageField.Models;
using DoWhatta.Platform.DTO.Features.Products.Models;
using DoWhatta.Platform.Entities;
using MediatR;


namespace DoWhatta.API.Features.ProductNavigations.Handler
{
    public class BulkAddProductNavigationHandler(IMapper mapper, IProductNavigationRepository productNavigationRepository) : IRequestHandler<BulkAddProductNavigationCommand, int>
    {

        public async Task<int> Handle(BulkAddProductNavigationCommand request, CancellationToken cancellationToken)
        {
            return await productNavigationRepository.AddRangeAsync(mapper.Map<List<ProductNavigation>>(request.builAddproductNavigationRequest.productNavigationList));
        }
    }
}

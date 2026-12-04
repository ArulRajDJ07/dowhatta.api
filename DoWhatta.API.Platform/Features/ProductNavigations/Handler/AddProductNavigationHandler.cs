using AutoMapper;
using DoWhatta.Platform.Data.Mediator.Handlers;
using DoWhatta.Platform.DTO.Features.ProductNavigations.Models;
using DoWhatta.Platform.Entities;
using DoWhatta.API.Repositories.Interface;
using DoWhatta.API.Features.ProductNavigations.Command;

namespace DoWhatta.API.Features.ProductNavigations.Handler
{
    public class AddProductNavigationHandler(IMapper mapper, IProductNavigationRepository productNavigationRepository)
        : BaseAddHandler<AddProductNavigationCommand, AddProductNavigationRequest, ProductNavigation, IProductNavigationRepository, ProductNavigationResponse>(mapper, productNavigationRepository);
    
    public class UpdateProductNavigationHandler(IMapper mapper, IProductNavigationRepository productNavigationRepository)
        : BaseUpdateHandler<UpdateProductNavigationCommand, AddProductNavigationRequest, ProductNavigation, IProductNavigationRepository, ProductNavigationResponse>(mapper, productNavigationRepository);
}
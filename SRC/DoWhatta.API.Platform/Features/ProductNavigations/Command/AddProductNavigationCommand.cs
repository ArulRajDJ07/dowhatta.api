using DoWhatta.Platform.Data.Mediator.BaseCommands;
using DoWhatta.Platform.DTO.Features.ProductNavigations.Models;

namespace DoWhatta.API.Features.ProductNavigations.Command
{
    public record AddProductNavigationCommand(AddProductNavigationRequest productNavigationRequest)
        : BaseAddCommand<AddProductNavigationRequest, ProductNavigationResponse>(productNavigationRequest);
    
    public record UpdateProductNavigationCommand(AddProductNavigationRequest productNavigationRequest)
        : BaseUpdateCommand<AddProductNavigationRequest, ProductNavigationResponse>(productNavigationRequest);
}
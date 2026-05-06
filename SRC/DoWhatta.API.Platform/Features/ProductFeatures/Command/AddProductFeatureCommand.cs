using DoWhatta.Platform.Data.Mediator.BaseCommands;
using DoWhatta.Platform.DTO.Features.ProductFeatures;
using DoWhatta.Platform.DTO.Features.ProductFeatures.Models;
using DoWhatta.Platform.DTO.Features.Products.Models;

namespace DoWhatta.API.Features.ProductFeatures.Command
{
    public record AddProductFeatureCommand(AddProductFeatureRequest ProductFeatureRequest) 
        : BaseAddCommand<AddProductFeatureRequest, ProductFeatureResponse>(ProductFeatureRequest);

    public record UpdateProductFeatureCommand(AddProductFeatureRequest ProductFeatureRequest)
         : BaseUpdateCommand<AddProductFeatureRequest, ProductFeatureResponse>(ProductFeatureRequest);


}

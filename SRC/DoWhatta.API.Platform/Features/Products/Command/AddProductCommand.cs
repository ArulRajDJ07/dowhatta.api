using DoWhatta.Platform.Data.Mediator.BaseCommands;
using DoWhatta.Platform.DTO.Features.ProductFeatures.Models;
using DoWhatta.Platform.DTO.Features.Products.Models;
using DoWhatta.Platform.Entities;

namespace DoWhatta.API.Features.Products.Command
{
    public record AddProductCommand(AddProductRequest productRequest): BaseAddCommand<AddProductRequest, ProductResponse>(productRequest);
    
    public record UpdateProductCommand(AddProductRequest productRequest): BaseUpdateCommand<AddProductRequest, ProductResponse>(productRequest);
}

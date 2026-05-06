using DoWhatta.Platform.Data.Mediator.BaseCommands;

namespace DoWhatta.API.Features.ProductFeatures.Command
{
    public record DeleteProductFeatureCommand(long Id) : BaseDeleteCommand<long>(Id);
}

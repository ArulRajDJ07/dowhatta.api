using DoWhatta.Platform.Data.Mediator.BaseCommands;

namespace DoWhatta.API.Features.FeaturePages.Command
{
    public record DeleteFeaturePageCommand(long Id) : BaseDeleteCommand<long>(Id);
}

    using DoWhatta.Platform.Data.Mediator.BaseCommands;
    using DoWhatta.Platform.DTO.Features.ProductNavigations.Models;

    namespace DoWhatta.API.Features.ProductNavigations.Command
    {
        public record DeleteProductNavigationCommand(long Id) : BaseDeleteCommand<long>(Id);
    }
    using DoWhatta.Platform.Data.Mediator.BaseCommands;
    using DoWhatta.Platform.DTO.Features.ProductNavigations.Models;

    namespace DoWhatta.API.Features.ProductNavigations.Command
    {
        public record BulkAddProductNavigationCommand(BulkAddProductNavigationRequest builAddproductNavigationRequest)
            : BaseAddCommand<BulkAddProductNavigationRequest, int>(builAddproductNavigationRequest);
    }
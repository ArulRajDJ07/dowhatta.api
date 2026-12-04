    using DoWhatta.Platform.Data.Mediator.BaseCommands;
    using DoWhatta.Platform.DTO.Features.EntityMasters.Models;

    namespace DoWhatta.API.Features.EntityMasters.Command
    {
        public record BulkAddEntityMasterCommand(BulkAddEntityMasterRequest bulkentityMasterRequest)
            : BaseAddCommand<BulkAddEntityMasterRequest, int>(bulkentityMasterRequest);
    }
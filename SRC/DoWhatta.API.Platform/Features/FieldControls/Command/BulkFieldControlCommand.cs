    using DoWhatta.Platform.Data.Mediator.BaseCommands;
    using DoWhatta.Platform.DTO.Features.FieldControls.Models;

    namespace DoWhatta.API.Features.FieldControls.Command
    {
        public record BulkAddFieldControlCommand(BulkAddFieldControlRequest fieldControlRequest)
            : BaseAddCommand<BulkAddFieldControlRequest, int>(fieldControlRequest);
    }
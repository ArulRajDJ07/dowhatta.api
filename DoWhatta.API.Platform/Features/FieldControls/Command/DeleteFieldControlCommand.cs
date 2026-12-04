    using DoWhatta.Platform.Data.Mediator.BaseCommands;
    using DoWhatta.Platform.DTO.Features.FieldControls.Models;

    namespace DoWhatta.API.Features.FieldControls.Command
    {
        public record DeleteFieldControlCommand(long Id) : BaseDeleteCommand<long>(Id);
    }
    using DoWhatta.Platform.Data.Mediator.BaseCommands;
    using DoWhatta.Platform.DTO.Features.Events.Models;

    namespace DoWhatta.API.Features.Events.Command
    {
        public record DeleteEventCommand(long Id) : BaseDeleteCommand<long>(Id);
    }
    using DoWhatta.Platform.Data.Mediator.BaseCommands;
    using DoWhatta.Platform.DTO.Features.Workflows.Models;

    namespace DoWhatta.API.Features.Workflows.Command
    {
        public record DeleteWorkflowCommand(long Id) : BaseDeleteCommand<long>(Id);
    }
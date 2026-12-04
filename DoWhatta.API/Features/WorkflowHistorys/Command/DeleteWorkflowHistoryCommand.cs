    using DoWhatta.Platform.Data.Mediator.BaseCommands;
    using DoWhatta.Platform.DTO.Features.WorkflowHistorys.Models;

    namespace DoWhatta.API.Features.WorkflowHistorys.Command
    {
        public record DeleteWorkflowHistoryCommand(long Id) : BaseDeleteCommand<long>(Id);
    }
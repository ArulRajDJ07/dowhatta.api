    using DoWhatta.Platform.Data.Mediator.BaseCommands;
    using DoWhatta.Platform.DTO.Features.PageSections.Models;

    namespace DoWhatta.API.Features.PageSections.Command
    {
        public record DeletePageSectionCommand(long Id) : BaseDeleteCommand<long>(Id);
    }
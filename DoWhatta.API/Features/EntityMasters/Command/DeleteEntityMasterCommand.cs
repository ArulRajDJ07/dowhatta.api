    using DoWhatta.Platform.Data.Mediator.BaseCommands;
    using DoWhatta.Platform.DTO.Features.EntityMasters.Models;

    namespace DoWhatta.API.Features.EntityMasters.Command
    {
        public record DeleteEntityMasterCommand(long Id) : BaseDeleteCommand<long>(Id);
    }
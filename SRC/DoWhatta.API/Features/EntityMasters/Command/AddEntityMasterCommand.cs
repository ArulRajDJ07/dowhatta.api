    using DoWhatta.Platform.Data.Mediator.BaseCommands;
    using DoWhatta.Platform.DTO.Features.EntityMasters.Models;

    namespace DoWhatta.API.Features.EntityMasters.Command
    {
        public record AddEntityMasterCommand(AddEntityMasterRequest entityMasterRequest)
            : BaseAddCommand<AddEntityMasterRequest, EntityMasterResponse>(entityMasterRequest);
    }
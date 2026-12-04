using DoWhatta.Platform.Data.Mediator.BaseCommands;
using DoWhatta.Platform.DTO.Features.EntityMasters.Models;

namespace DoWhatta.API.Product.Apps.Konnet.Features.EntityMasters.Command
    {
        public record AddEntityMasterCommand(AddEntityMasterRequest entityMasterRequest)
            : BaseAddCommand<AddEntityMasterRequest, EntityMasterResponse>(entityMasterRequest);
        
        public record UpdateEntityMasterCommand(AddEntityMasterRequest entityMasterRequest)
            : BaseUpdateCommand<AddEntityMasterRequest, EntityMasterResponse>(entityMasterRequest);
    }
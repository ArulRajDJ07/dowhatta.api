    using AutoMapper;
    using DoWhatta.Platform.Data.Mediator.Handlers;
    using DoWhatta.Platform.DTO.Features.EntityMasters.Models;
    using DoWhatta.Platform.Entities;
    using DoWhatta.API.Repositories.Interface;
    using DoWhatta.API.Features.EntityMasters.Command;

    namespace DoWhatta.API.Features.EntityMasters.Handler
    {
        public class AddEntityMasterHandler(IMapper mapper, IEntityMasterRepository entityMasterRepository)
            : BaseAddHandler<AddEntityMasterCommand, AddEntityMasterRequest, EntityMaster, IEntityMasterRepository, EntityMasterResponse>(mapper, entityMasterRepository);
    }
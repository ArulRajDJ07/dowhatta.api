using AutoMapper;
using DoWhatta.Platform.Data.Mediator.Handlers;
using DoWhatta.Platform.DTO.Features.EntityMasters.Models;
using DoWhatta.Platform.Entities;
using DoWhatta.API.Product.Apps.Konnet.Features.EntityMasters.Command;
using DoWhatta.API.Product.Data.Konnet.Repositories.Interfaces;

namespace DoWhatta.API.Product.Apps.Konnet.Features.EntityMasters.Handler
    {
        public class AddEntityMasterHandler(IMapper mapper, IEntityMasterRepository entityMasterRepository)
            : BaseAddHandler<AddEntityMasterCommand, AddEntityMasterRequest, EntityMaster, IEntityMasterRepository, EntityMasterResponse>(mapper, entityMasterRepository);
        
        public class UpdateEntityMasterHandler(IMapper mapper, IEntityMasterRepository entityMasterRepository)
            : BaseUpdateHandler<UpdateEntityMasterCommand, AddEntityMasterRequest, EntityMaster, IEntityMasterRepository, EntityMasterResponse>(mapper, entityMasterRepository);
    }
    using AutoMapper;
    using DoWhatta.Platform.Data.Mediator.Handlers;
    using DoWhatta.Platform.DTO.Features.EntityMasters.Models;
    using DoWhatta.Platform.Entities;
    using DoWhatta.API.Repositories.Interface;
    using DoWhatta.API.Features.EntityMasters.Query;

    namespace DoWhatta.API.Features.EntityMasters.Handler
    {
        public class FindAllEntityMasterHandler(IMapper mapper, IEntityMasterRepository entityMasterRepository)
            : FindAllHandler<FindAllEntityMasterQuery, EntityMasterResponse, EntityMaster, IEntityMasterRepository>(mapper, entityMasterRepository);
    }
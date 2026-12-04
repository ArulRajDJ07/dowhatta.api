using AutoMapper;
using DoWhatta.Platform.Data.Mediator.Handlers;
using DoWhatta.Platform.DTO.Features.EntityMasters.Models;
using DoWhatta.Platform.Entities;
using DoWhatta.API.Product.Apps.Konnet.Features.EntityMasters.Query;
using DoWhatta.API.Product.Data.Konnet.Repositories.Interfaces;

namespace DoWhatta.API.Product.Apps.Konnet.Features.EntityMasters.Handler
    {
        public class FindAllEntityMasterHandler(IMapper mapper, IEntityMasterRepository entityMasterRepository)
            : FindAllHandler<FindAllEntityMasterQuery, EntityMasterResponse, EntityMaster, IEntityMasterRepository>(mapper, entityMasterRepository);
    }
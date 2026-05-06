using AutoMapper;
using DoWhatta.Platform.DTO.Features.EntityMasters.Models;
using DoWhatta.Platform.Entities;

namespace DoWhatta.API.Product.Apps.Konnet.Features.EntityMasters.Mapper
    {
        public class EntityMasterMapper : Profile
        {
            public EntityMasterMapper()
            {
                CreateMap<AddEntityMasterRequest, EntityMaster>();
                CreateMap<EntityMaster, EntityMasterResponse>();
            }
        }
    }
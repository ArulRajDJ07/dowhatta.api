    using DoWhatta.Platform.Data.Mediator.Queries;
    using DoWhatta.Platform.DTO.Features.EntityMasters.Models;

    namespace DoWhatta.API.Features.EntityMasters.Query
    {
        public record FindAllEntityMasterQuery : BaseFindAllQuery<EntityMasterResponse>;
    }
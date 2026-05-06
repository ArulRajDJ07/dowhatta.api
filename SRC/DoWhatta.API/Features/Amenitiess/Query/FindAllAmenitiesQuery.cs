    using DoWhatta.Platform.Data.Mediator.Queries;
    using DoWhatta.Platform.DTO.Features.Amenitiess.Models;

    namespace DoWhatta.API.Features.Amenitiess.Query
    {
        public record FindAllAmenitiesQuery : BaseFindAllQuery<AmenitiesResponse>;
    }
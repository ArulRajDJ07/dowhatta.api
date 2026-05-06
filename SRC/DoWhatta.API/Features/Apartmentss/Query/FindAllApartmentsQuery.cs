    using DoWhatta.Platform.Data.Mediator.Queries;
    using DoWhatta.Platform.DTO.Features.Apartmentss.Models;

    namespace DoWhatta.API.Features.Apartmentss.Query
    {
        public record FindAllApartmentsQuery : BaseFindAllQuery<ApartmentsResponse>;
    }
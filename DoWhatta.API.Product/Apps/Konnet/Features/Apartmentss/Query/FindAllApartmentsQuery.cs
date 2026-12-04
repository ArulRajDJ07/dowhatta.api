using DoWhatta.Platform.Data.Mediator.Queries;
using DoWhatta.Platform.DTO.Features.Apartmentss.Models;

namespace DoWhatta.API.Product.Apps.Konnet.Features.Apartmentss.Query
    {
        public record FindAllApartmentsQuery : BaseFindAllQuery<ApartmentsResponse>;
    }
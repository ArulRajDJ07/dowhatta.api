    using DoWhatta.Platform.Data.Mediator.Queries;
    using DoWhatta.Platform.DTO.Features.FieldPartners.Models;

    namespace DoWhatta.API.Features.FieldPartners.Query
    {
        public record FindAllFieldPartnerQuery : BaseFindAllQuery<FieldPartnerResponse>;
    }
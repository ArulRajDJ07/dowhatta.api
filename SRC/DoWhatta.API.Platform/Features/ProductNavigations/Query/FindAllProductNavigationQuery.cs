    using DoWhatta.Platform.Data.Mediator.Queries;
    using DoWhatta.Platform.DTO.Features.ProductNavigations.Models;

    namespace DoWhatta.API.Features.ProductNavigations.Query
    {
        public record FindAllProductNavigationQuery : BaseFindAllQuery<ProductNavigationResponse>;
    }
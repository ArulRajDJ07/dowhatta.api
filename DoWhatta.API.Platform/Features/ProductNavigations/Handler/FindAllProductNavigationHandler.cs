    using AutoMapper;
    using DoWhatta.Platform.Data.Mediator.Handlers;
    using DoWhatta.Platform.DTO.Features.ProductNavigations.Models;
    using DoWhatta.Platform.Entities;
    using DoWhatta.API.Repositories.Interface;
    using DoWhatta.API.Features.ProductNavigations.Query;

    namespace DoWhatta.API.Features.ProductNavigations.Handler
    {
        public class FindAllProductNavigationHandler(IMapper mapper, IProductNavigationRepository productNavigationRepository)
            : FindAllHandler<FindAllProductNavigationQuery, ProductNavigationResponse, ProductNavigation, IProductNavigationRepository>(mapper, productNavigationRepository);
    }
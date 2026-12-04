using DoWhatta.API.Features.ProductNavigations.Assembler;
using DoWhatta.API.Features.ProductNavigations.Query;
using DoWhatta.API.Repositories.Interface;
using DoWhatta.Platform.DTO.Features.ProductNavigations.Models;
using MediatR;
using EntityNavigationPlatform = DoWhatta.Platform.Entities.NavigationPlatform;

namespace DoWhatta.API.Features.ProductNavigations.Handler
{
    public class GetStudioNavMenuHandler
        : IRequestHandler<GetStudioNavMenuQuery, NavMenu>
    {
        private readonly IProductNavigationRepository _repository;

        public GetStudioNavMenuHandler(IProductNavigationRepository repository)
        {
            _repository = repository;
        }

        public async Task<NavMenu> Handle(
            GetStudioNavMenuQuery request,
            CancellationToken cancellationToken)
        {
            var navigations = await _repository.GetAllAsync(request.ProductId);

            var filtered = navigations
                .Where(n =>
                    n.Platform == EntityNavigationPlatform.Studio &&
                    n.IsActive &&
                    n.IsVisible);

            return NavMenuAssembler.Build(filtered);
        }
    }
}

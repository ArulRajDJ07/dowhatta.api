using DoWhatta.Platform.Core.Runtime.Abstractions;
using DoWhatta.Platform.DTO.Runtime.Models;
using MediatR;

namespace DoWhatta.API.Product.Runtime.Query
{
    public sealed class BuildApplicationRuntimeContextHandler : IRequestHandler<BuildApplicationRuntimeContextQuery, ApplicationRuntimeContextDto>
    {
        #region Fields

        private readonly IRuntimeContextService _runtime;

        #endregion

        #region Ctor

        public BuildApplicationRuntimeContextHandler(IRuntimeContextService runtime)
        {
            _runtime = runtime;
        }

        #endregion

        #region Handle

        public Task<ApplicationRuntimeContextDto> Handle(BuildApplicationRuntimeContextQuery request, CancellationToken cancellationToken) =>
            _runtime.BuildRuntimeContext(request.OrganizationId, request.ProductId, request.Platform, cancellationToken);

        #endregion
    }
}

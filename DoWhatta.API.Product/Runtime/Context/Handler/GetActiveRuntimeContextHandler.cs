using System.Text.Json;
using DoWhatta.API.Product.Data.Konnet.Repositories.Interfaces;
using DoWhatta.API.Product.Runtime.Context.Models;
using DoWhatta.API.Product.Runtime.Context.Query;
using MediatR;

namespace DoWhatta.API.Product.Runtime.Context.Handler
{
    public class GetActiveRuntimeContextHandler(
        IApplicationContextSnapshotRepository snapshotRepository)
        : IRequestHandler<GetActiveRuntimeContextQuery, ApplicationRuntimeContextResponse>
    {
        #region Handle

        public async Task<ApplicationRuntimeContextResponse> Handle(GetActiveRuntimeContextQuery request, CancellationToken cancellationToken)
        {
            var active = await snapshotRepository.GetActiveByProductId(request.ProductId);

            if (active == null)
            {
                // Runtime must be deterministic: if no snapshot exists, return empty payload and version 0.
                return new ApplicationRuntimeContextResponse
                {
                    ProductId = request.ProductId,
                    Version = 0,
                    Payload = JsonDocument.Parse("{}").RootElement
                };
            }

            using var doc = JsonDocument.Parse(active.PayloadJson);

            return new ApplicationRuntimeContextResponse
            {
                ProductId = active.ProductId,
                Version = active.Version,
                Payload = doc.RootElement.Clone()
            };
        }

        #endregion
    }
}

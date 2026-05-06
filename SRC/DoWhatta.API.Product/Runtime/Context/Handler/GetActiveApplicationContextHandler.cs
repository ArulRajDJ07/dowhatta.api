using System.Text.Json;
using DoWhatta.API.Product.Data.Konnet.Repositories.Interfaces;
using DoWhatta.API.Product.Runtime.Context.Query;
using MediatR;

namespace DoWhatta.API.Product.Runtime.Context.Handler
{
    public class GetActiveApplicationContextHandler(IApplicationContextSnapshotRepository snapshotRepository)
        : IRequestHandler<GetActiveApplicationContextQuery, JsonDocument>
    {
        #region Handler

        public async Task<JsonDocument> Handle(GetActiveApplicationContextQuery request, CancellationToken cancellationToken)
        {
            var snapshot = await snapshotRepository.GetActiveByProductId(request.ProductId);

            var payload = snapshot?.PayloadJson ?? "{}";
            return JsonDocument.Parse(payload);
        }

        #endregion
    }
}

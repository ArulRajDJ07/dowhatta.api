using System.Text.Json;
using DoWhatta.API.Data.Repositories.Interface;
using DoWhatta.API.Runtime.Context.Query;
using MediatR;

namespace DoWhatta.API.Runtime.Context.Handler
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

using System.Text.Json;
using DoWhatta.API.Data.Repositories.Interface;
using DoWhatta.API.Studio.Publishing.Command;
using DoWhatta.API.Studio.Publishing.Models;
using DoWhatta.API.Studio.Publishing.Services;
using DoWhatta.Platform.Entities;
using MediatR;

namespace DoWhatta.API.Studio.Publishing.Handler
{
    public class PublishApplicationContextHandler(
        IApplicationContextSnapshotBuilder snapshotBuilder,
        IApplicationContextSnapshotRepository snapshotRepository)
        : IRequestHandler<PublishApplicationContextCommand, PublishApplicationContextResponse>
    {
        #region Handle

        public async Task<PublishApplicationContextResponse> Handle(PublishApplicationContextCommand request, CancellationToken cancellationToken)
        {
            var payload = await snapshotBuilder.Build(request.ProductId, cancellationToken);

            // Versioning
            var version = await snapshotRepository.GetNextVersion(request.ProductId);

            // Deactivate previous active snapshots
            await snapshotRepository.DeactivateAll(request.ProductId);

            var entity = new ApplicationContextSnapshot
            {
                ProductId = request.ProductId,
                Version = version,
                IsActive = true,
                PublishedAt = DateTimeOffset.UtcNow,
                PayloadJson = JsonSerializer.Serialize(payload, new JsonSerializerOptions
                {
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                    WriteIndented = false
                })
            };

            var created = await snapshotRepository.AddAsync(entity, cancellationToken);

            return new PublishApplicationContextResponse
            {
                SnapshotId = created.Id,
                ProductId = created.ProductId,
                Version = created.Version,
                PublishedAt = created.PublishedAt
            };
        }

        #endregion
    }
}

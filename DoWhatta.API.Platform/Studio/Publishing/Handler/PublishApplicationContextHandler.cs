using System.Text.Json;
using DoWhatta.API.Data.Repositories.Interface;
using DoWhatta.API.Studio.Publishing.Command;
using DoWhatta.API.Studio.Publishing.Models;
using DoWhatta.API.Studio.Publishing.Services;
using DoWhatta.API.Studio.Publishing.Validation;
using DoWhatta.Platform.Entities;
using MediatR;
using Microsoft.Extensions.Options;

namespace DoWhatta.API.Studio.Publishing.Handler
{
    public class PublishApplicationContextHandler(
        IApplicationContextSnapshotBuilder snapshotBuilder,
        IApplicationContextSnapshotRepository snapshotRepository,
        IPublishValidator validator,
        IOptions<PublishSettings> settings)
        : IRequestHandler<PublishApplicationContextCommand, PublishApplicationContextResponse>
    {
        #region Handle

        public async Task<PublishApplicationContextResponse> Handle(PublishApplicationContextCommand request, CancellationToken cancellationToken)
        {
            var payload = await snapshotBuilder.Build(request.ProductId, cancellationToken);

            // Validation: nothing is stored while there are blocking problems.
            var validation = validator.Validate(request.ProductId, payload);
            if (!validation.IsValid || (settings.Value.WarningsAsErrors && validation.Warnings.Count > 0))
                throw new PublishValidationException(validation);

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
                PublishedAt = created.PublishedAt,
                Warnings = validation.Warnings
            };
        }

        #endregion
    }
}

using DoWhatta.API.Data.Repositories.Interface;
using DoWhatta.API.Studio.Publishing.Command;
using DoWhatta.API.Studio.Publishing.Models;
using DoWhatta.API.Studio.Publishing.Services;
using DoWhatta.API.Studio.Publishing.Validation;
using DoWhatta.Platform.Core.Common;
using DoWhatta.Platform.Entities;
using MediatR;
using Microsoft.Extensions.Options;

namespace DoWhatta.API.Studio.Publishing.Handler
{
    public class PublishApplicationContextHandler(
        IApplicationContextSnapshotBuilder snapshotBuilder,
        IApplicationContextSnapshotRepository snapshotRepository,
        IPublishValidator validator,
        IAiDraftRepository drafts,
        IUserContextProvider userContext,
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
            var baseVersion = (await snapshotRepository.GetActiveByProductId(request.ProductId))?.Version;
            var publishedAt = DateTimeOffset.UtcNow;

            // Manifest: the hash covers everything but the manifest itself.
            var contentHash = SnapshotHasher.ComputeHash(SnapshotHasher.Serialize(payload))!;
            var draftIds = await drafts.ListUnpublishedIds(request.ProductId, cancellationToken);
            payload.Manifest = new SnapshotManifest
            {
                ProductId = request.ProductId,
                Version = version,
                BaseVersion = baseVersion,
                ContentHash = contentHash,
                MinRuntimeVersion = settings.Value.MinRuntimeVersion,
                PublishedAt = publishedAt,
                PublishedBy = CurrentUserId(),
                DraftIds = draftIds,
                Counts = new Dictionary<string, int>
                {
                    ["features"] = payload.Features.Count,
                    ["pages"] = payload.Pages.Count,
                    ["sections"] = payload.Sections.Count,
                    ["fields"] = payload.Fields.Count,
                    ["navigation"] = payload.Navigation.Count,
                    ["entities"] = payload.Entities.Count,
                    ["entityProperties"] = payload.EntityProperties.Count,
                    ["roles"] = payload.Roles.Count
                }
            };

            // Deactivate previous active snapshots
            await snapshotRepository.DeactivateAll(request.ProductId);

            var entity = new ApplicationContextSnapshot
            {
                ProductId = request.ProductId,
                Version = version,
                IsActive = true,
                PublishedAt = publishedAt,
                PayloadJson = SnapshotHasher.Serialize(payload)
            };

            var created = await snapshotRepository.AddAsync(entity, cancellationToken);
            await drafts.MarkPublished(draftIds, created.Version, cancellationToken);

            return new PublishApplicationContextResponse
            {
                SnapshotId = created.Id,
                ProductId = created.ProductId,
                Version = created.Version,
                PublishedAt = created.PublishedAt,
                Warnings = validation.Warnings,
                Manifest = payload.Manifest
            };
        }

        private int? CurrentUserId() => userContext.GetUserIdentity()?.Id;

        #endregion
    }
}

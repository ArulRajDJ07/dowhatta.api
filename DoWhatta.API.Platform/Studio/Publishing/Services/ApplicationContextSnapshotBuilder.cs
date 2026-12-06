using DoWhatta.API.Data.Repositories.Interface;
using DoWhatta.API.Repositories.Interface;
using DoWhatta.API.Studio.Publishing.Models;
using DoWhatta.Platform.Core.DependencyInjection;

namespace DoWhatta.API.Studio.Publishing.Services
{
    public class ApplicationContextSnapshotBuilder(
        IProductRepository productRepository,
        IProductFeatureRepository productFeatureRepository,
        IFeaturePageRepository featurePageRepository,
        IPageSectionRepository pageSectionRepository,
        IPageFieldRepository pageFieldRepository,
        IProductNavigationRepository productNavigationRepository,
        IEntityMetaModelRepository entityMetaModelRepository,
        IEntityPropertyMetaModelRepository entityPropertyMetaModelRepository,
        IProductRoleRepository productRoleRepository)
        : IApplicationContextSnapshotBuilder, IscopedService
    {
        #region Build

        public async Task<ApplicationContextSnapshotPayload> Build(int productId, CancellationToken cancellationToken = default)
        {
            var payload = new ApplicationContextSnapshotPayload
            {
                Product = await productRepository.FindByIdAsync(productId, cancellationToken)
            };

            // Features
            payload.Features = await productFeatureRepository.GetallProductFeatures(productId);
            var featureIds = payload.Features.Select(f => f.Id).ToHashSet();

            // Pages
            payload.Pages = (await featurePageRepository.FindAllAsync(p => featureIds.Contains(p.ProductFeatureId), cancellationToken)).ToList();
            var pageIds = payload.Pages.Select(p => p.Id).ToHashSet();

            // Sections
            payload.Sections = (await pageSectionRepository.FindAllAsync(s => pageIds.Contains(s.FeaturePageId), cancellationToken)).ToList();
            var sectionIds = payload.Sections.Select(s => s.Id).ToHashSet();

            // Fields
            payload.Fields = (await pageFieldRepository.FindAllAsync(f => sectionIds.Contains(f.PageSectionId), cancellationToken)).ToList();

            // Navigation
            payload.Navigation = await productNavigationRepository.GetAllAsync(productId);

            // Entities
            payload.Entities = (await entityMetaModelRepository.FindAllAsync(x => x.ProductId == productId, cancellationToken)).ToList();
            var entityIds = payload.Entities.Select(e => e.Id).ToList();

            // Properties are added per entity (AddEntityPropertyMetaModelRequest has no ProductId), so their
            // ProductId is usually 0. Select them through their entity; keep the ProductId match for rows that have it.
            payload.EntityProperties = (await entityPropertyMetaModelRepository.FindAllAsync(
                    x => entityIds.Contains(x.EntityMetaModelId) || x.ProductId == productId, cancellationToken))
                .OrderBy(x => x.EntityMetaModelId)
                .ThenBy(x => x.Id)
                .ToList();

            // Roles and what each may open
            payload.Roles = await productRoleRepository.ListByProduct(productId, cancellationToken);
            payload.RoleAccess = await productRoleRepository.ListAccess(payload.Roles.Select(r => r.Id).ToList(), cancellationToken);

            return payload;
        }

        #endregion
    }
}

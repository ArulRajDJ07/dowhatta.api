using DoWhatta.API.Data;
using DoWhatta.Platform.Core.DependencyInjection;
using DoWhatta.Platform.Entities;
using Microsoft.EntityFrameworkCore;

namespace DoWhatta.API.Studio.AiBuilder
{
    public interface IDraftApplier
    {
        /// <summary>
        /// Writes a checked plan to the product's metadata and marks the draft applied, all in one transaction.
        /// The draft must be tracked by the same context.
        /// </summary>
        Task Apply(AiDraft draft, DraftPlan plan, int? reviewerId, string? note, CancellationToken ct = default);
    }

    public sealed class DraftApplier(DoWhattaDBContext db) : IDraftApplier, IscopedService
    {
        public async Task Apply(AiDraft draft, DraftPlan plan, int? reviewerId, string? note, CancellationToken ct = default)
        {
            if (!plan.IsValid) throw new InvalidOperationException("A plan with errors cannot be applied.");

            // The connection retries on transient errors, so the transaction runs inside the execution strategy.
            var strategy = db.Database.CreateExecutionStrategy();
            await strategy.ExecuteAsync(async () =>
            {
                await using var tx = await db.Database.BeginTransactionAsync(ct);
                var ids = new Dictionary<int, int>(); // temporary id -> real id
                int Real(int id) => plan.TempIds.Contains(id) ? ids[id] : id;
                var now = DateTimeOffset.UtcNow;
                var newFeatures = new Dictionary<int, AiDraftItem>(); // real feature id -> the item that added it

                foreach (var change in plan.Changes)
                {
                    var item = change.Item;
                    switch (change.NewRow)
                    {
                        case ProductFeature feature:
                            item.AppliedRowId = await Insert(feature, f => f.Id = 0, ids, now, ct);
                            newFeatures[item.AppliedRowId.Value] = item;
                            break;
                        case FeaturePage page:
                            item.AppliedRowId = await Insert(page, p => { p.Id = 0; p.ProductFeatureId = Real(p.ProductFeatureId); }, ids, now, ct);
                            break;
                        case ProductRoleAccess access:
                            access.ProductFeatureId = Real(access.ProductFeatureId);
                            if (access.FeaturePageId is int accessPage) access.FeaturePageId = Real(accessPage);
                            access.Id = 0;
                            access.CreatedAt = now;
                            db.Set<ProductRoleAccess>().Add(access);
                            await db.SaveChangesAsync(ct);
                            item.AppliedRowId = access.Id;
                            break;
                        case PageSection section:
                            item.AppliedRowId = await Insert(section, s => { s.Id = 0; s.FeaturePageId = Real(s.FeaturePageId); }, ids, now, ct);
                            break;
                        case PageField field:
                            item.AppliedRowId = await Insert(field, f => { f.Id = 0; f.PageSectionId = Real(f.PageSectionId); }, ids, now, ct);
                            break;
                        case ProductNavigation menu:
                            item.AppliedRowId = await Insert(menu, m =>
                            {
                                m.Id = 0;
                                if (m.FeaturePageId is int p) m.FeaturePageId = Real(p);
                                if (m.ParentId is int parent) m.ParentId = Real(parent);
                                if (m.ProductFeatureId is int feature) m.ProductFeatureId = Real(feature);
                            }, ids, now, ct);
                            break;
                        case null when item.Kind == AiDraftItemKind.AddEntityProperty:
                            // A new column goes through the code builder, entered by a person.
                            item.Status = AiDraftItemStatus.NeedsCodeBuilder;
                            item.AppliedRowId = change.SetTargetId; // the entity
                            continue;
                        case null:
                            var target = Real(change.SetTargetId);
                            await SetJson(item.Kind, change.SetTarget!, target, change.SetJson!, ct);
                            item.AppliedRowId = target;
                            break;
                    }
                    item.Status = AiDraftItemStatus.Applied;
                }

                await SetDefaultPages(newFeatures, draft.Items, ct);

                draft.Status = AiDraftStatus.Applied;
                draft.ReviewedBy = reviewerId;
                draft.ReviewedAt = now;
                draft.ReviewNote = note;
                draft.AppliedAt = now;
                draft.Error = null;
                await db.SaveChangesAsync(ct);
                await tx.CommitAsync(ct);
            });
        }

        /// <summary>
        /// A feature the draft adds opens on its default page: the page its proposal names (DefaultPageRef), else its first page
        /// by display order. The page does not exist when the feature is inserted, so it is set here.
        /// </summary>
        private async Task SetDefaultPages(Dictionary<int, AiDraftItem> newFeatures, IEnumerable<AiDraftItem> items, CancellationToken ct)
        {
            foreach (var (featureId, item) in newFeatures)
            {
                var feature = await db.Set<ProductFeature>().FirstAsync(f => f.Id == featureId, ct);
                var wanted = DraftJson.Read<FeatureProposal>(item.PayloadJson).DefaultPageRef;
                var pageId = 0;
                if (!string.IsNullOrWhiteSpace(wanted))
                    pageId = items.FirstOrDefault(i => i.Kind == AiDraftItemKind.AddPage && string.Equals(i.Ref, wanted.Trim(), StringComparison.OrdinalIgnoreCase))?.AppliedRowId ?? 0;
                if (pageId == 0)
                    pageId = await db.Set<FeaturePage>().Where(p => p.ProductFeatureId == featureId && p.IsActive)
                        .OrderBy(p => p.DisplayOrder).ThenBy(p => p.Id).Select(p => p.Id).FirstOrDefaultAsync(ct);
                feature.DefaultPageId = pageId;
            }
        }

        /// <summary>Inserts a planned row and records its real id against its temporary one.</summary>
        private async Task<int> Insert<T>(T row, Action<T> prepare, Dictionary<int, int> ids, DateTimeOffset now, CancellationToken ct) where T : BaseEntity
        {
            var tempId = row.Id;
            prepare(row);
            row.CreatedAt = now;
            db.Set<T>().Add(row);
            await db.SaveChangesAsync(ct);
            ids[tempId] = row.Id;
            return row.Id;
        }

        private async Task SetJson(AiDraftItemKind kind, string target, int id, string json, CancellationToken ct)
        {
            switch (target)
            {
                case "section":
                    var section = await db.Set<PageSection>().FirstAsync(s => s.Id == id, ct);
                    if (kind == AiDraftItemKind.SetSaveConfig) section.SaveConfigJson = json;
                    else section.WorkflowJson = json;
                    break;
                case "page":
                    (await db.Set<FeaturePage>().FirstAsync(p => p.Id == id, ct)).WorkflowJson = json;
                    break;
                case "feature":
                    (await db.Set<ProductFeature>().FirstAsync(f => f.Id == id, ct)).WorkflowJson = json;
                    break;
                default:
                    throw new InvalidOperationException($"Unknown target '{target}'.");
            }
            await db.SaveChangesAsync(ct);
        }
    }
}

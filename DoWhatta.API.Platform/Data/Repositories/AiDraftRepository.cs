using DoWhatta.API.Data.Repositories.Interface;
using DoWhatta.Platform.Core.DependencyInjection;
using DoWhatta.Platform.Data.Base;
using DoWhatta.Platform.Entities;
using Microsoft.EntityFrameworkCore;

namespace DoWhatta.API.Data.Repositories
{
    public class AiDraftRepository(DoWhattaDBContext context)
        : BaseRepository<AiDraft>(context), IAiDraftRepository, IscopedService
    {
        public Task<List<AiDraft>> ListByProduct(int productId, AiDraftStatus? status, CancellationToken ct = default) =>
            DbSet.AsNoTracking()
                .Where(d => d.ProductId == productId && (status == null || d.Status == status))
                .OrderByDescending(d => d.Id)
                .ToListAsync(ct);

        public async Task<AiDraft?> GetWithItems(int productId, int draftId, CancellationToken ct = default)
        {
            var draft = await DbSet
                .Include(d => d.Items)
                .FirstOrDefaultAsync(d => d.ProductId == productId && d.Id == draftId, ct);
            if (draft is not null)
                draft.Items = draft.Items.OrderBy(i => i.Sequence).ThenBy(i => i.Id).ToList();
            return draft;
        }

        public Task<List<int>> ListUnpublishedIds(int productId, CancellationToken ct = default) =>
            DbSet.AsNoTracking()
                .Where(d => d.ProductId == productId && d.Status == AiDraftStatus.Applied && d.PublishedVersion == null)
                .OrderBy(d => d.Id)
                .Select(d => d.Id)
                .ToListAsync(ct);

        public async Task MarkPublished(IReadOnlyCollection<int> draftIds, int version, CancellationToken ct = default)
        {
            if (draftIds.Count == 0) return;
            var drafts = await DbSet.Where(d => draftIds.Contains(d.Id)).ToListAsync(ct);
            foreach (var d in drafts) d.PublishedVersion = version;
            await context.SaveChangesAsync(ct);
        }

        public Task SaveChanges(CancellationToken ct = default) => context.SaveChangesAsync(ct);
    }
}

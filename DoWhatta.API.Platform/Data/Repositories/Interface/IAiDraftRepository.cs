using DoWhatta.Platform.Core.DependencyInjection;
using DoWhatta.Platform.Data.Base;
using DoWhatta.Platform.Entities;

namespace DoWhatta.API.Data.Repositories.Interface
{
    public interface IAiDraftRepository : IBaseRepository<AiDraft>, IscopedService
    {
        /// <summary>Drafts of a product, newest first, without their items.</summary>
        Task<List<AiDraft>> ListByProduct(int productId, AiDraftStatus? status, CancellationToken ct = default);

        /// <summary>A draft with its items in apply order, tracked for changes.</summary>
        Task<AiDraft?> GetWithItems(int productId, int draftId, CancellationToken ct = default);

        /// <summary>Ids of applied drafts that no published version includes yet.</summary>
        Task<List<int>> ListUnpublishedIds(int productId, CancellationToken ct = default);

        /// <summary>Records that <paramref name="version"/> first published these drafts.</summary>
        Task MarkPublished(IReadOnlyCollection<int> draftIds, int version, CancellationToken ct = default);

        Task SaveChanges(CancellationToken ct = default);
    }
}

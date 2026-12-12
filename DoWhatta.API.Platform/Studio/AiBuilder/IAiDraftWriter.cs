using DoWhatta.Platform.Entities;

namespace DoWhatta.API.Studio.AiBuilder
{
    /// <summary>What the writer gets: the ask, and the product as the model should see it.</summary>
    public sealed record AiWriteRequest(int ProductId, string Ask, string ProductContextJson);

    public sealed class AiWriteResult
    {
        public List<AiDraftItem> Items { get; } = new();
        public string? Summary { get; set; }
        public string Model { get; set; } = string.Empty;
        public int InputTokens { get; set; }
        public int OutputTokens { get; set; }
        public int CacheReadTokens { get; set; }
        public int CacheWriteTokens { get; set; }
        public int FixRounds { get; set; }
        /// <summary>Set when the model stopped without a usable draft (refusal, limits).</summary>
        public string? Error { get; set; }
    }

    /// <summary>Turns an ask into draft items. The items are checked with <paramref name="check"/> as the writer goes.</summary>
    public interface IAiDraftWriter
    {
        bool IsConfigured { get; }

        Task<AiWriteResult> Write(AiWriteRequest request, Func<IReadOnlyList<AiDraftItem>, DraftPlan> check, CancellationToken ct = default);
    }
}

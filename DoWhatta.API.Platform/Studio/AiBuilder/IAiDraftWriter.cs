using DoWhatta.Platform.Entities;

namespace DoWhatta.API.Studio.AiBuilder
{
    /// <summary>One message of a design chat. Role is "user" or "assistant".</summary>
    public sealed record AiChatTurn(string Role, string Text);

    /// <summary>
    /// What the writer gets: the ask, and the product as the model should see it. In a design chat, <paramref name="History"/> holds
    /// the conversation so far (the last turn is the person's) and <paramref name="PendingItems"/> the proposal on the canvas, which
    /// the writer revises instead of starting over.
    /// </summary>
    public sealed record AiWriteRequest(
        int ProductId, string Ask, string ProductContextJson,
        IReadOnlyList<AiChatTurn>? History = null, IReadOnlyList<AiDraftItem>? PendingItems = null);

    public sealed class AiWriteResult
    {
        public List<AiDraftItem> Items { get; } = new();
        public string? Summary { get; set; }
        /// <summary>Set in a design chat when the writer needs an answer before it goes on.</summary>
        public string? Question { get; set; }
        public List<string> Choices { get; } = new();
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

        /// <summary>"claude" for the model, "standin" for the scripted stand-in used without a key.</summary>
        string Provider => "claude";

        Task<AiWriteResult> Write(AiWriteRequest request, Func<IReadOnlyList<AiDraftItem>, DraftPlan> check, CancellationToken ct = default);
    }
}

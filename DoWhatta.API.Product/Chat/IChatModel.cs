using System.Text.Json.Nodes;

namespace DoWhatta.API.Product.Chat
{
    /// <summary>A tool the model may call. The schema never contains the confirmation token: the model must not be able to confirm.</summary>
    public sealed record ChatToolDef(string Name, string Description, JsonObject InputSchema);

    public sealed record ChatToolCall(string Id, string Name, JsonObject Arguments);
    public sealed record ChatToolResult(string CallId, string Text, bool IsError);

    /// <summary>One entry of the conversation as the loop keeps it: text of the user or of the assistant, an assistant tool call, or the results.</summary>
    public sealed record ChatTurn(string Role, string? Text = null, IReadOnlyList<ChatToolCall>? Calls = null, IReadOnlyList<ChatToolResult>? Results = null, object? Raw = null);

    public sealed record ChatModelReply(string Text, IReadOnlyList<ChatToolCall> Calls, int InputTokens, int OutputTokens, object? Raw = null);

    /// <summary>The model behind the assistant. Swappable (a setting), and fakeable in tests.</summary>
    public interface IChatModel
    {
        bool IsConfigured { get; }
        Task<ChatModelReply> NextAsync(string system, IReadOnlyList<ChatTurn> turns, IReadOnlyList<ChatToolDef> tools, CancellationToken ct);
    }
}

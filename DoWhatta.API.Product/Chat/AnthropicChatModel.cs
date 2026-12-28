using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Anthropic;
using Anthropic.Models.Beta.Messages;
using Microsoft.Extensions.Options;

namespace DoWhatta.API.Product.Chat
{
    /// <summary>The assistant's model: Claude through the Anthropic API. Same SDK and key handling as the Platform's AI builder.</summary>
    public sealed class AnthropicChatModel(IOptions<ChatOptions> options) : IChatModel
    {
        private readonly ChatOptions _settings = options.Value;
        public bool IsConfigured => !string.IsNullOrWhiteSpace(_settings.ApiKey);

        public async Task<ChatModelReply> NextAsync(string system, IReadOnlyList<ChatTurn> turns, IReadOnlyList<ChatToolDef> tools, CancellationToken ct)
        {
            var client = new AnthropicClient { ApiKey = _settings.ApiKey };
            var messages = new List<BetaMessageParam>();
            foreach (var t in turns)
            {
                if (t.Role == "assistant")
                {
                    // Keep the model's own blocks (including tool calls) exactly as it sent them.
                    if (t.Raw is IReadOnlyList<BetaContentBlockParam> raw) messages.Add(new BetaAssistantMessageParam { Content = raw.ToList() });
                    else messages.Add(new BetaAssistantMessageParam { Content = t.Text ?? "" });
                }
                else if (t.Results is { Count: > 0 })
                    messages.Add(new BetaUserMessageParam
                    {
                        Content = t.Results.Select(r => (BetaContentBlockParam)new BetaToolResultBlockParam { ToolUseID = r.CallId, Content = r.Text, IsError = r.IsError }).ToList()
                    });
                else messages.Add(new BetaUserMessageParam { Content = t.Text ?? "" });
            }

            var response = await client.Beta.Messages.Create(new MessageCreateParams
            {
                Model = _settings.Model,
                MaxTokens = _settings.MaxTokens,
                // Instructions first and cached: they and the tool list are the same for every message of a product and role.
                System = new List<BetaTextBlockParam> { new() { Text = system, CacheControl = new BetaCacheControlEphemeral() } },
                Tools = tools.Select(Tool).ToList(),
                ToolChoice = new BetaToolChoiceAuto(),
                Messages = messages
            }, ct);

            var text = new StringBuilder();
            var calls = new List<ChatToolCall>();
            foreach (var block in response.Content)
            {
                if (block.TryPickToolUse(out var use))
                    calls.Add(new ChatToolCall(use.ID, use.Name, (JsonNode.Parse(JsonSerializer.Serialize(use.Input)) as JsonObject) ?? new JsonObject()));
                else if (block.TryPickText(out var t)) text.Append(t.Text);
            }
            var raw2 = response.Content.Select(b => new BetaContentBlockParam(b.Json)).ToList();
            return new ChatModelReply(text.ToString().Trim(), calls, (int)response.Usage.InputTokens, (int)response.Usage.OutputTokens, raw2);
        }

        private static BetaToolUnion Tool(ChatToolDef d) => new BetaTool
        {
            Name = d.Name,
            Description = d.Description,
            InputSchema = InputSchema.FromRawUnchecked(JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(d.InputSchema.ToJsonString())!)
        };
    }
}

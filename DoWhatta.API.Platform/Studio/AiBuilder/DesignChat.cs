using System.Collections.Concurrent;
using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text.Json.Serialization;
using DoWhatta.API.Studio.Publishing.Services;
using DoWhatta.Platform.Core.Common;
using DoWhatta.Platform.Core.DependencyInjection;
using DoWhatta.Platform.Entities;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DoWhatta.API.Studio.AiBuilder
{
    public sealed class DesignChatMessage
    {
        /// <summary>"user" or "assistant".</summary>
        [Required] public string Role { get; set; } = "user";
        [Required, MaxLength(4000)] public string Text { get; set; } = string.Empty;
    }

    public sealed class DesignChatRequest
    {
        /// <summary>The whole conversation so far, oldest first. The last message is the person's.</summary>
        [Required] public List<DesignChatMessage> Messages { get; set; } = new();

        /// <summary>The proposal now on the canvas, minus items the person removed or changed, so the AI revises it.</summary>
        public List<DraftItemInput>? PendingItems { get; set; }
    }

    /// <summary>Where a proposed row sits: the feature, page, section or menu it goes under. Ref for a row the proposal adds, Id for an existing one.</summary>
    public sealed record DesignChatParent(string Kind, string? Ref, int? Id);

    public sealed record DesignChatItem(
        int Sequence, [property: JsonConverter(typeof(JsonStringEnumConverter))] AiDraftItemKind Kind, string? Ref, string DisplayName,
        DesignChatParent? Parent, string? Rationale, JsonElement Payload);

    public sealed record DesignChatQuestion(string Text, List<string> Choices);

    public sealed record DesignChatProposal(string? Summary, List<DesignChatItem> Items, DraftValidation Validation, List<EntityPropertyProposal> NewColumns);

    /// <param name="Status">ok, unavailable (no AI provider is set up) or error.</param>
    /// <param name="Proposal">The whole proposal, not only what changed this turn. Null when there is none yet.</param>
    public sealed record DesignChatResponse(string Status, string Reply, DesignChatQuestion? Question, DesignChatProposal? Proposal, string Provider);

    public sealed record DesignChatConfig(bool Available, string Provider, string? Model);

    public sealed class DesignChatAcceptRequest
    {
        [Required, MaxLength(4000)] public string Ask { get; set; } = string.Empty;
        [MaxLength(2000)] public string? Summary { get; set; }
        [Required] public List<DraftItemInput> Items { get; set; } = new();
    }

    public sealed record CreatedRow(int Sequence, [property: JsonConverter(typeof(JsonStringEnumConverter))] AiDraftItemKind Kind, string? Ref, int? RowId);

    /// <summary>What accepting wrote. CreatedIds maps each item's ref to the id of the row it created; items without a ref are keyed "item:N".</summary>
    public sealed record DesignChatAccepted(AiDraftResponse Draft, Dictionary<string, int> CreatedIds, List<CreatedRow> Created);

    public interface IDesignChatService
    {
        DesignChatConfig Config();
        Task<DesignChatResponse> Message(int productId, DesignChatRequest request, CancellationToken ct = default);
        Task<DesignChatAccepted> Accept(int productId, DesignChatAcceptRequest request, CancellationToken ct = default);
    }

    /// <summary>
    /// The chat behind "Design by AI". A message goes to the AI builder with the whole conversation and the proposal on the canvas; the
    /// answer is a question for the person, a proposal, or both. Nothing is saved until <see cref="Accept"/>, which stores the items as a
    /// draft and applies it with the same checks as the drafts API. Stateless: the web client holds the conversation, so there is no new table.
    /// </summary>
    public sealed class DesignChatService(
        IAiDraftWriter writer,
        IApplicationContextSnapshotBuilder builder,
        IDraftPlanner planner,
        IAiDraftService drafts,
        IUserContextProvider userContext,
        IStudioProductAccess access,
        IOptions<AiBuilderSettings> options,
        ILogger<DesignChatService> logger) : IDesignChatService, IscopedService
    {
        private const int MaxMessages = 40;
        private static readonly ConcurrentDictionary<long, Queue<DateTimeOffset>> Recent = new();

        public DesignChatConfig Config() => new(writer.IsConfigured, writer.Provider, writer.Provider == "claude" ? options.Value.Model : null);

        public async Task<DesignChatResponse> Message(int productId, DesignChatRequest request, CancellationToken ct = default)
        {
            await access.EnsureAsync(productId, ct);
            if (request.Messages.Count is 0 or > MaxMessages) throw new ValidationException($"Send between 1 and {MaxMessages} messages.");
            if (request.Messages.Any(m => m.Role is not ("user" or "assistant") || string.IsNullOrWhiteSpace(m.Text)))
                throw new ValidationException("Every message needs a role (user or assistant) and some text.");
            if (request.Messages[^1].Role != "user") throw new ValidationException("The last message must be the person's.");

            if (!writer.IsConfigured)
                return new DesignChatResponse("unavailable",
                    "The AI builder is not set up yet, so I cannot chat. Ask whoever runs Studio to set AiBuilder:ApiKey.", null, null, writer.Provider);
            if (!WithinLimit()) throw new ValidationException("Too many messages in the last hour. Try again later.");

            var pending = new List<AiDraftItem>();
            foreach (var (input, index) in (request.PendingItems ?? []).Select((x, i) => (x, i)))
            {
                try
                {
                    pending.Add(new AiDraftItem
                    {
                        Sequence = index + 1,
                        Kind = input.Kind,
                        Ref = string.IsNullOrWhiteSpace(input.Ref) ? null : input.Ref.Trim(),
                        PayloadJson = DraftJson.Normalize(input.Kind, input.Payload),
                        Rationale = input.Rationale
                    });
                }
                catch (JsonException ex) { throw new ValidationException($"Pending item {index + 1} ({input.Kind}): {ex.Message}"); }
            }

            var payload = await builder.Build(productId, ct);
            if (payload.Product is null) throw new KeyNotFoundException($"Product {productId} not found.");
            var history = request.Messages.Select(m => new AiChatTurn(m.Role, m.Text.Trim())).ToList();

            AiWriteResult result;
            try
            {
                result = await writer.Write(
                    new AiWriteRequest(productId, history[^1].Text, ProductContext.Build(payload), history, pending),
                    items => planner.Plan(productId, payload, items), ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Design chat failed for product {ProductId}", productId);
                return new DesignChatResponse("error", "Something went wrong while I was thinking. Try again in a moment.", null, null, writer.Provider);
            }

            var question = string.IsNullOrWhiteSpace(result.Question) ? null : new DesignChatQuestion(result.Question.Trim(), result.Choices.ToList());
            var proposal = result.Items.Count == 0 ? null : BuildProposal(productId, payload, result);
            if (question is null && proposal is null && result.Error is not null)
                return new DesignChatResponse("error", result.Error, null, null, writer.Provider);

            var reply = result.Summary?.Trim();
            if (string.IsNullOrEmpty(reply)) reply = question?.Text ?? (proposal is null ? "I have nothing to propose yet. Tell me more." : "Here is the proposal.");
            return new DesignChatResponse("ok", reply, question, proposal, writer.Provider);
        }

        public async Task<DesignChatAccepted> Accept(int productId, DesignChatAcceptRequest request, CancellationToken ct = default)
        {
            await access.EnsureAsync(productId, ct);
            if (request.Items.Count == 0) throw new ValidationException("There is nothing to accept.");

            // Check first, so a proposal that cannot be applied leaves no draft behind.
            var created = await drafts.Create(productId, new CreateDraftRequest { Ask = request.Ask, Summary = request.Summary, Items = request.Items }, ct);
            try
            {
                var applied = await drafts.Approve(productId, created.DraftId, new ReviewRequest { Note = "Accepted in the design chat." }, ct);
                var rows = applied.Items.Where(i => i.Status != AiDraftItemStatus.Removed).OrderBy(i => i.Sequence)
                    .Select(i => new CreatedRow(i.Sequence, i.Kind, i.Ref, i.AppliedRowId)).ToList();
                var ids = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                foreach (var row in rows.Where(r => r.RowId is not null))
                    ids[row.Ref ?? $"item:{row.Sequence}"] = row.RowId!.Value;
                return new DesignChatAccepted(applied, ids, rows);
            }
            catch (DraftValidationException)
            {
                await drafts.Reject(productId, created.DraftId, new ReviewRequest { Note = "Could not be applied: it would add publish errors." }, ct);
                throw;
            }
        }

        private DesignChatProposal BuildProposal(int productId, DoWhatta.API.Studio.Publishing.Models.ApplicationContextSnapshotPayload payload, AiWriteResult result)
        {
            var plan = planner.Plan(productId, payload, result.Items);
            var items = result.Items.OrderBy(i => i.Sequence).Select(i => ToItem(i)).ToList();
            var columns = result.Items.Where(i => i.Kind == AiDraftItemKind.AddEntityProperty)
                .Select(i => DraftJson.Read<EntityPropertyProposal>(i.PayloadJson)).ToList();
            return new DesignChatProposal(result.Summary, items, new DraftValidation(plan.Errors, plan.Warnings), columns);
        }

        public static DesignChatItem ToItem(AiDraftItem i)
        {
            using var doc = JsonDocument.Parse(string.IsNullOrWhiteSpace(i.PayloadJson) ? "{}" : i.PayloadJson);
            var p = doc.RootElement.Clone();
            string? S(string name) => p.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
            int? N(string name) => p.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out var n) ? n : null;
            DesignChatParent? Parent(string kind, string refName, string idName) =>
                S(refName) is { Length: > 0 } r ? new(kind, r, null) : N(idName) is int id ? new(kind, null, id) : null;

            var (name, parent) = i.Kind switch
            {
                AiDraftItemKind.AddFeature => (S("name"), null),
                AiDraftItemKind.AddPage => (S("title"), Parent("feature", "featureRef", "featureId")),
                AiDraftItemKind.AddSection => (S("title"), Parent("page", "pageRef", "pageId")),
                AiDraftItemKind.AddField => (S("label"), Parent("section", "sectionRef", "sectionId")),
                AiDraftItemKind.AddMenuItem => (S("name"), Parent("menu", "parentRef", "parentId") ?? Parent("feature", "featureRef", "featureId")),
                AiDraftItemKind.GrantRoleAccess => ($"{S("roleKey")} access",
                    Parent("page", "pageRef", "pageId") ?? Parent("feature", "featureRef", "featureId")),
                AiDraftItemKind.SetSaveConfig => ("Save settings", Parent("section", "sectionRef", "sectionId")),
                AiDraftItemKind.SetWorkflow => ($"Workflow ({S("target")})", new DesignChatParent(S("target") ?? "feature", S("ref"), N("id"))),
                AiDraftItemKind.AddEntityProperty => ($"{S("entityName")}.{S("propertyName")}", null),
                _ => (null, null)
            };
            return new DesignChatItem(i.Sequence, i.Kind, i.Ref, name ?? i.Kind.ToString(), parent, i.Rationale, p);
        }

        /// <summary>At most 60 chat messages an hour for each person, in this instance's memory (a cost guard, not a security control).</summary>
        private bool WithinLimit()
        {
            var user = userContext.GetUserIdentity()?.Id ?? 0;
            var queue = Recent.GetOrAdd(user, _ => new Queue<DateTimeOffset>());
            lock (queue)
            {
                var now = DateTimeOffset.UtcNow;
                while (queue.Count > 0 && now - queue.Peek() > TimeSpan.FromHours(1)) queue.Dequeue();
                if (queue.Count >= options.Value.ChatMessagesPerHour) return false;
                queue.Enqueue(now);
                return true;
            }
        }
    }
}

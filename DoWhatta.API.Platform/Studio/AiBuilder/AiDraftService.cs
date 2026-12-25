using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text.Json.Serialization;
using DoWhatta.API.Data.Repositories.Interface;
using DoWhatta.API.Studio.Publishing.Models;
using DoWhatta.API.Studio.Publishing.Services;
using DoWhatta.API.Studio.Publishing.Validation;
using DoWhatta.Platform.Core.Common;
using DoWhatta.Platform.Core.DependencyInjection;
using DoWhatta.Platform.Entities;
using Microsoft.Extensions.Logging;

namespace DoWhatta.API.Studio.AiBuilder
{
    public sealed class CreateDraftRequest
    {
        /// <summary>What to change, in plain words, e.g. "Add a site photo to partner tasks".</summary>
        [Required, MaxLength(4000)] public string Ask { get; set; } = string.Empty;

        /// <summary>Optional. Given: a draft written by hand with these items, and no model call. Empty: the AI builder writes it.</summary>
        public List<DraftItemInput>? Items { get; set; }

        /// <summary>Summary for a draft written by hand.</summary>
        [MaxLength(2000)] public string? Summary { get; set; }
    }

    public sealed class ReviewRequest
    {
        [MaxLength(2000)] public string? Note { get; set; }
    }

    public sealed record AiDraftItemResponse(
        int ItemId, int Sequence, [property: JsonConverter(typeof(JsonStringEnumConverter))] AiDraftItemKind Kind, string? Ref,
        JsonElement Payload, string? Rationale, [property: JsonConverter(typeof(JsonStringEnumConverter))] AiDraftItemStatus Status,
        int? AppliedRowId, string? Error);

    public sealed record DraftValidation(List<PublishIssue> Errors, List<PublishIssue> Warnings);

    public sealed record AiDraftResponse(
        int DraftId, int ProductId, string Ask, [property: JsonConverter(typeof(JsonStringEnumConverter))] AiDraftStatus Status,
        int? BaseVersion, string? Summary, string? Model, int InputTokens, int OutputTokens, int CacheReadTokens, int CacheWriteTokens,
        int FixRounds, DraftValidation? Validation, string? Error, int? RequestedBy, DateTimeOffset? CreatedAt, int? ReviewedBy,
        DateTimeOffset? ReviewedAt, string? ReviewNote, DateTimeOffset? AppliedAt, int? PublishedVersion, List<AiDraftItemResponse> Items);

    /// <summary>Thrown when approving a draft that would add publish errors; the controller answers 400 with them.</summary>
    public sealed class DraftValidationException(int draftId, DraftValidation validation)
        : Exception($"Draft {draftId} would add {validation.Errors.Count} validation error(s).")
    {
        public DraftValidation Validation { get; } = validation;
    }

    /// <summary>Thrown when the AI builder has no API key; the controller answers 503.</summary>
    public sealed class AiBuilderNotConfiguredException()
        : Exception("The AI builder is not configured (AiBuilder:ApiKey). Drafts can still be written by hand by sending items.");

    public interface IAiDraftService
    {
        Task<List<AiDraftResponse>> List(int productId, AiDraftStatus? status, CancellationToken ct = default);
        Task<AiDraftResponse> Get(int productId, int draftId, CancellationToken ct = default);
        Task<AiDraftResponse> Create(int productId, CreateDraftRequest request, CancellationToken ct = default);
        Task<DraftValidation> Check(int productId, int draftId, CancellationToken ct = default);
        Task<AiDraftResponse> RemoveItem(int productId, int draftId, int itemId, CancellationToken ct = default);
        Task<AiDraftResponse> Approve(int productId, int draftId, ReviewRequest request, CancellationToken ct = default);
        Task<AiDraftResponse> Reject(int productId, int draftId, ReviewRequest request, CancellationToken ct = default);
    }

    /// <summary>
    /// Drafts of metadata changes and their review. A draft is written by the AI builder from an ask, or by hand;
    /// either way nothing changes until a person approves it, and approving re-checks it against the product as it is
    /// then. Missing products or drafts throw <see cref="KeyNotFoundException"/> (404); bad input or a draft in the
    /// wrong state throws <see cref="ValidationException"/> (400).
    /// </summary>
    public sealed class AiDraftService(
        IAiDraftRepository drafts,
        IApplicationContextSnapshotRepository snapshots,
        IApplicationContextSnapshotBuilder builder,
        IDraftPlanner planner,
        IDraftApplier applier,
        IAiDraftWriter writer,
        IUserContextProvider userContext,
        IStudioProductAccess access,
        ILogger<AiDraftService> logger) : IAiDraftService, IscopedService
    {
        public async Task<List<AiDraftResponse>> List(int productId, AiDraftStatus? status, CancellationToken ct = default)
        {
            await access.EnsureAsync(productId, ct);
            return (await drafts.ListByProduct(productId, status, ct)).Select(d => ToResponse(d, includeItems: false)).ToList();
        }

        public async Task<AiDraftResponse> Get(int productId, int draftId, CancellationToken ct = default) =>
            ToResponse(await Find(productId, draftId, ct), includeItems: true);

        public async Task<AiDraftResponse> Create(int productId, CreateDraftRequest request, CancellationToken ct = default)
        {
            await access.EnsureAsync(productId, ct);
            if (string.IsNullOrWhiteSpace(request.Ask)) throw new ValidationException("Say what the draft should change (ask).");
            var payload = await builder.Build(productId, ct);
            if (payload.Product is null) throw new KeyNotFoundException($"Product {productId} not found.");

            var byHand = request.Items is { Count: > 0 };
            if (!byHand && !writer.IsConfigured) throw new AiBuilderNotConfiguredException();

            var draft = await drafts.AddAsync(new AiDraft
            {
                ProductId = productId,
                OrganizationId = userContext.OrganizationId is long org ? (int)org : null,
                Ask = request.Ask.Trim(),
                Status = byHand ? AiDraftStatus.Proposed : AiDraftStatus.Generating,
                BaseVersion = (await snapshots.GetActiveByProductId(productId))?.Version,
                Summary = request.Summary,
                RequestedBy = userContext.GetUserIdentity()?.Id,
                CreatedAt = DateTimeOffset.UtcNow
            }, ct);

            if (byHand)
            {
                var sequence = 0;
                foreach (var input in request.Items!)
                {
                    string json;
                    try { json = DraftJson.Normalize(input.Kind, input.Payload); }
                    catch (JsonException ex) { throw new ValidationException($"Item {sequence + 1} ({input.Kind}): {ex.Message}"); }
                    draft.Items.Add(new AiDraftItem
                    {
                        Sequence = ++sequence,
                        Kind = input.Kind,
                        Ref = string.IsNullOrWhiteSpace(input.Ref) ? null : input.Ref.Trim(),
                        PayloadJson = json,
                        Rationale = input.Rationale,
                        CreatedAt = DateTimeOffset.UtcNow
                    });
                }
            }
            else
            {
                await Generate(draft, payload, ct);
            }

            var plan = planner.Plan(productId, payload, draft.Items);
            draft.ValidationJson = JsonSerializer.Serialize(new DraftValidation(plan.Errors, plan.Warnings), DraftJson.Options);
            await drafts.SaveChanges(ct);
            return await Get(productId, draft.Id, ct);
        }

        private async Task Generate(AiDraft draft, ApplicationContextSnapshotPayload payload, CancellationToken ct)
        {
            try
            {
                var result = await writer.Write(
                    new AiWriteRequest(draft.ProductId, draft.Ask, ProductContext.Build(payload)),
                    items => planner.Plan(draft.ProductId, payload, items),
                    ct);

                foreach (var item in result.Items)
                {
                    item.CreatedAt = DateTimeOffset.UtcNow;
                    draft.Items.Add(item);
                }
                draft.Summary = result.Summary;
                draft.Model = result.Model;
                draft.InputTokens = result.InputTokens;
                draft.OutputTokens = result.OutputTokens;
                draft.CacheReadTokens = result.CacheReadTokens;
                draft.CacheWriteTokens = result.CacheWriteTokens;
                draft.FixRounds = result.FixRounds;
                draft.Error = Truncate(result.Error);
                draft.Status = result.Items.Count > 0 ? AiDraftStatus.Proposed : AiDraftStatus.Failed;
                if (draft.Status == AiDraftStatus.Failed && draft.Error is null)
                    draft.Error = "The AI builder proposed no changes.";
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "AI builder failed for draft {DraftId}", draft.Id);
                draft.Status = AiDraftStatus.Failed;
                draft.Error = Truncate($"The AI builder failed: {ex.Message}");
            }
        }

        public async Task<DraftValidation> Check(int productId, int draftId, CancellationToken ct = default)
        {
            var draft = await Find(productId, draftId, ct);
            var plan = planner.Plan(productId, await builder.Build(productId, ct), draft.Items);
            var validation = new DraftValidation(plan.Errors, plan.Warnings);
            if (draft.Status == AiDraftStatus.Proposed)
            {
                draft.ValidationJson = JsonSerializer.Serialize(validation, DraftJson.Options);
                await drafts.SaveChanges(ct);
            }
            return validation;
        }

        public async Task<AiDraftResponse> RemoveItem(int productId, int draftId, int itemId, CancellationToken ct = default)
        {
            var draft = await FindProposed(productId, draftId, ct);
            var item = draft.Items.FirstOrDefault(i => i.Id == itemId)
                ?? throw new KeyNotFoundException($"Draft {draftId} has no item {itemId}.");
            item.Status = AiDraftItemStatus.Removed;
            await drafts.SaveChanges(ct);
            return await Get(productId, draftId, ct);
        }

        public async Task<AiDraftResponse> Approve(int productId, int draftId, ReviewRequest request, CancellationToken ct = default)
        {
            var draft = await FindProposed(productId, draftId, ct);
            if (draft.Items.All(i => i.Status == AiDraftItemStatus.Removed))
                throw new ValidationException("Every item of this draft was removed; reject it instead.");

            // Re-check against the product as it is now: it may have changed since the draft was written.
            var plan = planner.Plan(productId, await builder.Build(productId, ct), draft.Items);
            var validation = new DraftValidation(plan.Errors, plan.Warnings);
            draft.ValidationJson = JsonSerializer.Serialize(validation, DraftJson.Options);
            if (!plan.IsValid)
            {
                await drafts.SaveChanges(ct);
                throw new DraftValidationException(draftId, validation);
            }

            await applier.Apply(draft, plan, userContext.GetUserIdentity()?.Id, request.Note, ct);
            return await Get(productId, draftId, ct);
        }

        public async Task<AiDraftResponse> Reject(int productId, int draftId, ReviewRequest request, CancellationToken ct = default)
        {
            var draft = await FindProposed(productId, draftId, ct);
            draft.Status = AiDraftStatus.Rejected;
            draft.ReviewedBy = userContext.GetUserIdentity()?.Id;
            draft.ReviewedAt = DateTimeOffset.UtcNow;
            draft.ReviewNote = request.Note;
            await drafts.SaveChanges(ct);
            return await Get(productId, draftId, ct);
        }

        private async Task<AiDraft> Find(int productId, int draftId, CancellationToken ct)
        {
            await access.EnsureAsync(productId, ct);
            return await drafts.GetWithItems(productId, draftId, ct)
                ?? throw new KeyNotFoundException($"Product {productId} has no draft {draftId}.");
        }

        private async Task<AiDraft> FindProposed(int productId, int draftId, CancellationToken ct)
        {
            var draft = await Find(productId, draftId, ct);
            if (draft.Status != AiDraftStatus.Proposed)
                throw new ValidationException($"Draft {draftId} is {draft.Status}; only a proposed draft can be changed, approved or rejected.");
            return draft;
        }

        private static string? Truncate(string? text) => text is { Length: > 2000 } ? text[..2000] : text;

        private static AiDraftResponse ToResponse(AiDraft d, bool includeItems) => new(
            d.Id, d.ProductId, d.Ask, d.Status, d.BaseVersion, d.Summary, d.Model, d.InputTokens, d.OutputTokens,
            d.CacheReadTokens, d.CacheWriteTokens, d.FixRounds,
            string.IsNullOrEmpty(d.ValidationJson) ? null : JsonSerializer.Deserialize<DraftValidation>(d.ValidationJson, DraftJson.Options),
            d.Error, d.RequestedBy, d.CreatedAt, d.ReviewedBy, d.ReviewedAt, d.ReviewNote, d.AppliedAt, d.PublishedVersion,
            includeItems
                ? d.Items.OrderBy(i => i.Sequence).Select(i => new AiDraftItemResponse(
                    i.Id, i.Sequence, i.Kind, i.Ref, ParsePayload(i.PayloadJson), i.Rationale, i.Status, i.AppliedRowId, i.Error)).ToList()
                : new List<AiDraftItemResponse>());

        private static JsonElement ParsePayload(string json)
        {
            using var doc = JsonDocument.Parse(string.IsNullOrWhiteSpace(json) ? "{}" : json);
            return doc.RootElement.Clone();
        }
    }
}

using System.Text;
using System.Text.Json;
using Anthropic;
using Anthropic.Core;
using Anthropic.Models.Beta.Messages;
using DoWhatta.Platform.Entities;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DoWhatta.API.Studio.AiBuilder
{
    /// <summary>
    /// Writes drafts with Claude. The model sees the product (pages, sections, fields, menus, save configs and the
    /// code-builder entities) and can only call propose_* tools, which add items to the draft; it cannot change
    /// anything itself. When it is done, the draft is checked with the publish validator and the problems are sent
    /// back for at most <see cref="AiBuilderSettings.MaxFixRounds"/> rounds. Refusals are re-served by the API's
    /// server-side fallback.
    /// </summary>
    public sealed class ClaudeDraftWriter(IOptions<AiBuilderSettings> options, ILogger<ClaudeDraftWriter> logger)
        : IAiDraftWriter
    {
        private const string FallbackBeta = "server-side-fallback-2026-07-01";

        private readonly AiBuilderSettings _settings = options.Value;

        public bool IsConfigured => !string.IsNullOrWhiteSpace(_settings.ApiKey);

        public async Task<AiWriteResult> Write(AiWriteRequest request, Func<IReadOnlyList<AiDraftItem>, DraftPlan> check, CancellationToken ct = default)
        {
            if (!IsConfigured) throw new AiBuilderNotConfiguredException();

            var client = new AnthropicClient { ApiKey = _settings.ApiKey };
            var result = new AiWriteResult { Model = _settings.Model };
            var items = result.Items;
            var chat = request.History is { Count: > 0 };
            if (request.PendingItems is not null) items.AddRange(request.PendingItems);

            List<BetaMessageParam> messages = chat
                ? request.History!.Select(t => t.Role == "assistant"
                    ? (BetaMessageParam)new BetaAssistantMessageParam { Content = t.Text }
                    : new BetaUserMessageParam { Content = t.Text }).ToList()
                : [new BetaUserMessageParam { Content = $"Product {request.ProductId}. Change requested:\n\n{request.Ask}" }];

            var system = new List<BetaTextBlockParam>
            {
                new() { Text = Instructions },
                new() { Text = "Product metadata (JSON):\n" + request.ProductContextJson, CacheControl = new BetaCacheControlEphemeral() }
            };

            for (var call = 0; call < _settings.MaxModelCalls; call++)
            {
                var response = await client.Beta.Messages.Create(new MessageCreateParams
                {
                    Model = _settings.Model,
                    MaxTokens = _settings.MaxTokens,
                    Betas = [FallbackBeta],
                    Fallbacks = new Default(),
                    Thinking = new BetaThinkingConfigAdaptive(),
                    OutputConfig = new BetaOutputConfig { Effort = ParseEffort(_settings.Effort) },
                    System = chat ? [.. system, new() { Text = ChatInstructions + DescribeProposal(items) }] : system,
                    Tools = chat ? ChatTools : Tools,
                    ToolChoice = new BetaToolChoiceAuto(),
                    Messages = messages
                }, ct);

                result.InputTokens += (int)response.Usage.InputTokens;
                result.OutputTokens += (int)response.Usage.OutputTokens;
                result.CacheReadTokens += (int)(response.Usage.CacheReadInputTokens ?? 0);
                result.CacheWriteTokens += (int)(response.Usage.CacheCreationInputTokens ?? 0);

                var stop = response.StopReason?.Raw();
                if (stop == "refusal")
                {
                    result.Error = "The model declined this request.";
                    items.Clear();
                    return result;
                }

                var toolUses = new List<BetaToolUseBlock>();
                var text = new StringBuilder();
                foreach (var block in response.Content)
                {
                    if (block.TryPickToolUse(out var use)) toolUses.Add(use);
                    else if (block.TryPickText(out var t)) text.Append(t.Text);
                }
                messages.Add(new BetaAssistantMessageParam { Content = response.Content.Select(b => new BetaContentBlockParam(b.Json)).ToList() });

                if (stop == "max_tokens")
                {
                    result.Error = "The model ran out of output tokens; the draft may be incomplete.";
                    if (toolUses.Count > 0) return result; // a cut-off tool call is not run
                }

                var ask = toolUses.FirstOrDefault(u => u.Name == "ask_user");
                if (ask is not null)
                {
                    // The model needs an answer: run any proposals it made alongside, then hand the question to the person.
                    foreach (var u in toolUses.Where(u => u.Name != "ask_user")) RunTool(u, items);
                    result.Question = ask.Input.TryGetValue("question", out var q) && q.ValueKind == JsonValueKind.String ? q.GetString() : null;
                    if (ask.Input.TryGetValue("choices", out var c) && c.ValueKind == JsonValueKind.Array)
                        result.Choices.AddRange(c.EnumerateArray().Where(x => x.ValueKind == JsonValueKind.String).Select(x => x.GetString()!).Take(4));
                    if (text.Length > 0) result.Summary = text.ToString().Trim();
                    return result;
                }

                if (toolUses.Count > 0)
                {
                    messages.Add(new BetaUserMessageParam { Content = toolUses.Select(u => (BetaContentBlockParam)RunTool(u, items)).ToList() });
                    continue;
                }

                // The model says it is done: check the draft.
                if (text.Length > 0) result.Summary = text.ToString().Trim();
                if (items.Count == 0) return result;

                var plan = check(items);
                if (plan.IsValid || result.FixRounds >= _settings.MaxFixRounds) return result;

                result.FixRounds++;
                messages.Add(new BetaUserMessageParam { Content = DescribeProblems(plan) });
            }

            logger.LogWarning("AI builder stopped after {Calls} model calls for product {ProductId}", _settings.MaxModelCalls, request.ProductId);
            result.Error ??= $"Stopped after {_settings.MaxModelCalls} model calls; the draft may be incomplete.";
            return result;
        }

        private BetaToolResultBlockParam RunTool(BetaToolUseBlock use, List<AiDraftItem> items)
        {
            BetaToolResultBlockParam Reply(string content, bool error = false) =>
                new() { ToolUseID = use.ID, Content = content, IsError = error };

            if (use.Name == "remove_item")
            {
                var seq = use.Input.TryGetValue("sequence", out var s) && s.ValueKind == JsonValueKind.Number ? s.GetInt32() : 0;
                var removed = items.RemoveAll(i => i.Sequence == seq);
                return removed > 0 ? Reply($"Removed item {seq}.") : Reply($"There is no item {seq}.", true);
            }

            if (!KindByTool.TryGetValue(use.Name, out var kind)) return Reply($"Unknown tool {use.Name}.", true);
            if (items.Count >= _settings.MaxItems) return Reply($"A draft holds at most {_settings.MaxItems} items.", true);

            var input = JsonSerializer.SerializeToElement(use.Input);
            string json;
            try { json = DraftJson.Normalize(kind, input); }
            catch (JsonException ex) { return Reply($"Could not read the proposal: {ex.Message}", true); }

            var reference = input.TryGetProperty("ref", out var r) && r.ValueKind == JsonValueKind.String ? r.GetString() : null;
            if (!string.IsNullOrWhiteSpace(reference) && items.Any(i => string.Equals(i.Ref, reference, StringComparison.OrdinalIgnoreCase)))
                return Reply($"Ref '{reference}' is already used; pick another.", true);

            var item = new AiDraftItem
            {
                Sequence = items.Count == 0 ? 1 : items.Max(i => i.Sequence) + 1,
                Kind = kind,
                Ref = string.IsNullOrWhiteSpace(reference) ? null : reference.Trim(),
                PayloadJson = json,
                Rationale = input.TryGetProperty("rationale", out var why) && why.ValueKind == JsonValueKind.String ? why.GetString() : null
            };
            items.Add(item);
            return Reply($"Added item {item.Sequence}{(item.Ref is null ? "" : $" (ref '{item.Ref}')")}.");
        }

        private static string DescribeProposal(List<AiDraftItem> items)
        {
            if (items.Count == 0) return "\n\nThe proposal on the canvas is empty.";
            var sb = new StringBuilder("\n\nThe proposal on the canvas now (sequence, kind, ref, payload). Revise it with the tools; do not repeat items that are already right:\n");
            foreach (var i in items.OrderBy(i => i.Sequence)) sb.AppendLine($"{i.Sequence}. {i.Kind} ref={i.Ref ?? "-"} {i.PayloadJson}");
            return sb.ToString();
        }

        private static string DescribeProblems(DraftPlan plan)
        {
            var sb = new StringBuilder("The draft was checked with the publish validator. Fix these errors with the tools ")
                .AppendLine("(remove_item, then propose again), then reply with the updated summary. \"item:N\" is the item with sequence N.");
            foreach (var e in plan.Errors) sb.AppendLine($"- ERROR {e.Code} at {e.Path}: {e.Message}");
            foreach (var w in plan.Warnings) sb.AppendLine($"- warning {w.Code} at {w.Path}: {w.Message}");
            return sb.ToString();
        }

        private static ApiEnum<string, Effort> ParseEffort(string? effort) => (effort ?? "high").Trim().ToLowerInvariant() switch
        {
            "low" => Effort.Low,
            "medium" => Effort.Medium,
            "xhigh" => Effort.Xhigh,
            "max" => Effort.Max,
            _ => Effort.High
        };

        #region Prompt and tools

        private const string Instructions = """
            You are the AI builder inside DoWhatta Studio. DoWhatta products are metadata: features contain pages,
            pages contain sections, sections contain fields; menus point at pages; a section's SaveConfigJson says how
            its record is saved; WorkflowJson on a feature, page or section lists actions per event (OnLoad, OnSave,
            OnFieldChange_<Field>). A section's EntityName names a code-builder entity, and each field binds to one of
            that entity's properties through EntityFieldName.

            Turn the person's request into a draft by calling the propose_* tools. You cannot change the product: a
            person reviews the draft and approves it. Rules:
            - Use ids from the product metadata for rows that exist. For rows the draft adds, give each a short ref
              (e.g. "photos-page") and refer to it from later items (pageRef, sectionRef, ref). Propose parents first.
            - Reuse what exists: prefer adding a field to an existing section over a new page.
            - Bind every field to an existing entity property. If the property does not exist, also call
              propose_entity_property; a person adds that column in the code builder, so say so in your summary.
              Never invent new entities.
            - Copy the shape of existing SaveConfigJson and WorkflowJson in this product; keep property spellings as
              they are (for example "EnitityDataBinding").
            - fieldType is one of the names in fieldTypes. Menu platform is Portal or Mobile.
            - Keep the draft to what was asked. When the request is unclear, make the smallest reasonable change and
              say what you assumed.
            When you have proposed everything, reply with a short summary for the reviewer: what the draft adds, any
            new columns, and any assumptions. Plain text, no more than 120 words.
            """;

        private const string ChatInstructions = """


            You are talking with a Studio builder in a chat. The proposal you build with the propose_* tools is shown on the
            canvas next to the chat and is saved only if the builder accepts it. In this chat:
            - Ask what you need with ask_user, one question at a time, with two to four short choices the builder can tap.
              Typical questions: who uses the feature, what one record holds, where it appears in the menu, who may do what.
              Do not ask what the product metadata already answers, and do not ask more than four questions in all.
            - When the builder has answered enough, propose with the tools, then reply in at most 60 words: what the
              proposal now holds and anything you assumed. A new feature needs, in order: propose_feature, its pages, their
              sections and fields, menus (a category first if one is new), and propose_role_access for the roles that may open it.
            - Menus: reuse an existing category (parentId from the menus in the metadata) rather than making a new one.
            - Role access can only be given to roles the product already has (roleKey). If the builder names one that does not
              exist, say so.
            - When the builder asks for a change, revise the proposal (remove_item, then propose again) instead of starting over.
            """;

        private static readonly Dictionary<string, AiDraftItemKind> KindByTool = new()
        {
            ["propose_feature"] = AiDraftItemKind.AddFeature,
            ["propose_role_access"] = AiDraftItemKind.GrantRoleAccess,
            ["propose_page"] = AiDraftItemKind.AddPage,
            ["propose_section"] = AiDraftItemKind.AddSection,
            ["propose_field"] = AiDraftItemKind.AddField,
            ["propose_menu_item"] = AiDraftItemKind.AddMenuItem,
            ["propose_save_config"] = AiDraftItemKind.SetSaveConfig,
            ["propose_workflow"] = AiDraftItemKind.SetWorkflow,
            ["propose_entity_property"] = AiDraftItemKind.AddEntityProperty
        };

        private static JsonElement Prop(string type, string description, bool nullable = false) =>
            JsonSerializer.SerializeToElement(new Dictionary<string, object>
            {
                ["type"] = nullable ? new[] { type, "null" } : type,
                ["description"] = description
            });

        private static JsonElement Choice(string description, params string[] values) =>
            JsonSerializer.SerializeToElement(new Dictionary<string, object>
            {
                ["type"] = "string",
                ["enum"] = values,
                ["description"] = description
            });

        private static BetaTool Tool(string name, string description, Dictionary<string, JsonElement> properties)
        {
            properties["rationale"] = Prop("string", "One sentence for the reviewer: why this item.");
            return new BetaTool
            {
                Name = name,
                Description = description,
                Strict = true,
                InputSchema = Schema(properties)
            };
        }

        /// <summary>Strict tools need additionalProperties false, which InputSchema has no property for.</summary>
        private static InputSchema Schema(Dictionary<string, JsonElement> properties) =>
            InputSchema.FromRawUnchecked(new Dictionary<string, JsonElement>
            {
                ["type"] = JsonSerializer.SerializeToElement("object"),
                ["properties"] = JsonSerializer.SerializeToElement(properties),
                ["required"] = JsonSerializer.SerializeToElement(properties.Keys.ToList()),
                ["additionalProperties"] = JsonSerializer.SerializeToElement(false)
            });

        private static readonly List<BetaToolUnion> Tools =
        [
            Tool("propose_feature", "Add a new feature (a group of pages, e.g. \"Site Visits\"). Propose it before its pages.", new()
            {
                ["ref"] = Prop("string", "Draft-local name for this feature, used by later items."),
                ["name"] = Prop("string", "Feature name shown to people."),
                ["code"] = Prop("string", "Short unique code, lowercase with dashes, e.g. site-visits."),
                ["menu"] = Prop("string", "Menu text for the feature, or null to use the name.", nullable: true),
                ["description"] = Prop("string", "Optional description.", nullable: true),
                ["featureType"] = Prop("string", "Feature type like those of existing features, or null.", nullable: true),
                ["defaultRoute"] = Prop("string", "Route the feature opens first, e.g. site-visits/add, or null.", nullable: true),
                ["defaultPageRef"] = Prop("string", "Ref of the page (proposed later) that opens first, or null for the first page.", nullable: true),
                ["displayOrder"] = Prop("integer", "Order among the product's features; use the highest existing order plus 10."),
                ["hasFeatureMenu"] = Prop("boolean", "Whether the feature has its own menu entry.")
            }),
            Tool("propose_role_access", "Let an existing role open a feature, or only one page of it. Give exactly one of featureId and featureRef.", new()
            {
                ["ref"] = Prop("string", "Draft-local name, or null.", nullable: true),
                ["roleKey"] = Prop("string", "RoleKey of an existing role of the product."),
                ["featureId"] = Prop("integer", "Id of an existing feature, or null when featureRef is given.", nullable: true),
                ["featureRef"] = Prop("string", "Ref of a feature this draft adds, or null.", nullable: true),
                ["pageId"] = Prop("integer", "Id of one existing page to limit the access to, or null for the whole feature.", nullable: true),
                ["pageRef"] = Prop("string", "Ref of one page this draft adds, or null.", nullable: true),
                ["canEdit"] = Prop("boolean", "Whether the role may also edit, not only view.")
            }),
            Tool("propose_page", "Add a page to an existing feature (featureId) or to a feature this draft adds (featureRef). Give exactly one of them.", new()
            {
                ["ref"] = Prop("string", "Draft-local name for this page, used by later items."),
                ["featureId"] = Prop("integer", "Id of an existing feature, or null when featureRef is given.", nullable: true),
                ["featureRef"] = Prop("string", "Ref of a feature this draft adds, or null.", nullable: true),
                ["title"] = Prop("string", "Page title."),
                ["slug"] = Prop("string", "URL slug, lowercase with dashes, unique in the feature."),
                ["entityName"] = Prop("string", "Code-builder entity the page works on."),
                ["description"] = Prop("string", "Optional description.", nullable: true),
                ["showInMenu"] = Prop("boolean", "Whether the page appears in menus."),
                ["displayOrder"] = Prop("integer", "Order among the feature's pages.")
            }),
            Tool("propose_section", "Add a section to an existing page (pageId) or to a page this draft adds (pageRef). Give exactly one of them.", new()
            {
                ["ref"] = Prop("string", "Draft-local name for this section, used by later items."),
                ["pageId"] = Prop("integer", "Id of an existing page, or null when pageRef is given.", nullable: true),
                ["pageRef"] = Prop("string", "Ref of a page this draft adds, or null.", nullable: true),
                ["title"] = Prop("string", "Section title."),
                ["entityName"] = Prop("string", "Code-builder entity the section's fields bind to."),
                ["description"] = Prop("string", "Optional description.", nullable: true),
                ["displayOrder"] = Prop("integer", "Order on the page."),
                ["layoutTemplate"] = Prop("integer", "Layout template number, or null for the default.", nullable: true)
            }),
            Tool("propose_field", "Add a field to an existing section (sectionId) or to a section this draft adds (sectionRef). Give exactly one of them.", new()
            {
                ["ref"] = Prop("string", "Draft-local name for this field.", nullable: true),
                ["sectionId"] = Prop("integer", "Id of an existing section, or null when sectionRef is given.", nullable: true),
                ["sectionRef"] = Prop("string", "Ref of a section this draft adds, or null.", nullable: true),
                ["label"] = Prop("string", "Label shown to users."),
                ["entityFieldName"] = Prop("string", "Property of the section's entity this field binds to."),
                ["fieldType"] = Prop("string", "A name from fieldTypes, e.g. TextBox, DropDown, ImageUpload."),
                ["isRequired"] = Prop("boolean", "Whether a value is required."),
                ["placeholder"] = Prop("string", "Placeholder text, or null.", nullable: true),
                ["tooltip"] = Prop("string", "Tooltip, or null.", nullable: true),
                ["optionsJson"] = Prop("string", "JSON text of options for choice fields, or null.", nullable: true),
                ["validationRulesJson"] = Prop("string", "JSON text of validation rules, or null.", nullable: true),
                ["displayOrder"] = Prop("integer", "Order in the section."),
                ["width"] = Prop("integer", "Column width (1-12), or null.", nullable: true)
            }),
            Tool("propose_menu_item", "Add a menu item that opens a page.", new()
            {
                ["ref"] = Prop("string", "Draft-local name for this menu item.", nullable: true),
                ["name"] = Prop("string", "Text shown in the menu."),
                ["route"] = Prop("string", "Route the item opens, like the routes of existing menus, or null for a category.", nullable: true),
                ["platform"] = Choice("Where the menu shows.", "Portal", "Mobile"),
                ["parentId"] = Prop("integer", "Id of an existing parent menu or category, or null.", nullable: true),
                ["featureId"] = Prop("integer", "Id of an existing feature, or null.", nullable: true),
                ["featureRef"] = Prop("string", "Ref of a feature this draft adds, or null.", nullable: true),
                ["pageId"] = Prop("integer", "Id of an existing page, or null.", nullable: true),
                ["pageRef"] = Prop("string", "Ref of a page this draft adds, or null.", nullable: true),
                ["type"] = Choice("Menu opens a page; Category groups menus.", "Menu", "Category"),
                ["parentRef"] = Prop("string", "Ref of a category this draft adds, or null.", nullable: true),
                ["icon"] = Prop("string", "Icon name like those of existing menus, or null.", nullable: true),
                ["displayOrder"] = Prop("integer", "Order among siblings.")
            }),
            Tool("propose_save_config", "Replace a section's SaveConfigJson (how its record is saved).", new()
            {
                ["sectionId"] = Prop("integer", "Id of an existing section, or null when sectionRef is given.", nullable: true),
                ["sectionRef"] = Prop("string", "Ref of a section this draft adds, or null.", nullable: true),
                ["saveConfigJson"] = Prop("string", "The whole save config as JSON text, shaped like this product's others.")
            }),
            Tool("propose_workflow", "Replace the WorkflowJson of a feature, page or section.", new()
            {
                ["target"] = Choice("What the workflow belongs to.", "feature", "page", "section"),
                ["id"] = Prop("integer", "Id of an existing row, or null when ref is given.", nullable: true),
                ["ref"] = Prop("string", "Ref of a page or section this draft adds, or null.", nullable: true),
                ["workflowJson"] = Prop("string", "The whole workflow as JSON text, shaped like this product's others.")
            }),
            Tool("propose_entity_property", "Ask for a new column on an existing code-builder entity. A person adds it in the code builder; the draft never adds it itself.", new()
            {
                ["entityName"] = Prop("string", "Existing entity name."),
                ["propertyName"] = Prop("string", "New property name, PascalCase."),
                ["propertyType"] = Choice("C# type of the property.", "string", "int", "long", "decimal", "double", "bool", "DateTime", "DateTimeOffset", "DateOnly", "TimeOnly", "Guid"),
                ["isRequired"] = Prop("boolean", "Whether a value is required. Prefer false so existing rows stay valid."),
                ["maxLength"] = Prop("integer", "Max length for strings, or null.", nullable: true)
            }),
            new BetaTool
            {
                Name = "remove_item",
                Description = "Remove an item from the draft by its sequence number.",
                Strict = true,
                InputSchema = Schema(new Dictionary<string, JsonElement> { ["sequence"] = Prop("integer", "Sequence number of the item.") })
            }
        ];

        private static readonly List<BetaToolUnion> ChatTools =
        [
            .. Tools,
            new BetaTool
            {
                Name = "ask_user",
                Description = "Ask the builder one question and wait for the answer. Use it before proposing when you lack something you need.",
                Strict = true,
                InputSchema = Schema(new Dictionary<string, JsonElement>
                {
                    ["question"] = Prop("string", "The question, in plain words."),
                    ["choices"] = JsonSerializer.SerializeToElement(new Dictionary<string, object>
                    {
                        ["type"] = "array",
                        ["items"] = new Dictionary<string, string> { ["type"] = "string" },
                        ["description"] = "Two to four short answers the builder can tap."
                    })
                })
            }
        ];

        #endregion
    }
}

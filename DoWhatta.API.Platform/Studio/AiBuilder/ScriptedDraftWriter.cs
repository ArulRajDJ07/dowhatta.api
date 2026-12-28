using System.Text.Json;
using DoWhatta.Platform.Entities;

namespace DoWhatta.API.Studio.AiBuilder
{
    /// <summary>
    /// A stand-in for the AI builder, used when no model key is set (<c>AiBuilder:Provider</c> = "StandIn"). It calls no model: it
    /// plays one fixed conversation, "add a Site Visits feature", so Studio's chat panel, canvas, review and publish can be built and
    /// tried before the key is there. It reads the product's real ids (roles, menu categories, the feature order) from the same
    /// metadata the model would see, so what it proposes is checked by the real planner. Anything else the person asks gets one
    /// sentence that says what it can do.
    /// </summary>
    public sealed class ScriptedDraftWriter : IAiDraftWriter
    {
        public bool IsConfigured => true;
        public string Provider => "standin";

        public Task<AiWriteResult> Write(AiWriteRequest request, Func<IReadOnlyList<AiDraftItem>, DraftPlan> check, CancellationToken ct = default)
        {
            var result = new AiWriteResult { Model = "stand-in (scripted, no AI model)" };
            var users = (request.History ?? [new AiChatTurn("user", request.Ask)]).Where(t => t.Role == "user").Select(t => t.Text).ToList();

            // The script starts at the first message that mentions a visit; the answers come after it.
            var start = users.FindIndex(t => t.Contains("visit", StringComparison.OrdinalIgnoreCase));
            if (start < 0)
            {
                result.Question = "I am the stand-in assistant (no AI key is set), so I know one example only: adding a Site Visits feature. Shall we do that?";
                result.Choices.Add("Add a Site Visits feature for field partners");
                return Task.FromResult(result);
            }

            var answers = users.Skip(start + 1).ToList();
            var ctx = Context.Read(request.ProductContextJson);
            var items = new List<AiDraftItem>();
            AiDraftItem Add(AiDraftItemKind kind, string? reference, string why, object payload)
            {
                var item = new AiDraftItem
                {
                    Sequence = items.Count + 1,
                    Kind = kind,
                    Ref = reference,
                    Rationale = why,
                    PayloadJson = JsonSerializer.Serialize(payload, DraftJson.Options)
                };
                items.Add(item);
                return item;
            }

            if (answers.Count == 0)
            {
                result.Question = "Who will use Site Visits?";
                result.Choices.AddRange(["Field Partners add them, Owners read them", "Everyone"]);
                return Task.FromResult(result);
            }

            // Step 1: the feature.
            Add(AiDraftItemKind.AddFeature, "visits", "The home of everything about site visits.",
                new FeatureProposal("Site Visits", "site-visits", "Site Visits", "Visits to apartments by field partners.", "Form", "site-visits/add", "add-visit", ctx.NextFeatureOrder, true));
            if (answers.Count == 1)
            {
                result.Summary = "I added a feature called Site Visits.";
                result.Question = "What should one visit record?";
                result.Choices.AddRange(["Apartment, date, notes, photos", "Same, plus a status (Planned, Done)"]);
                return Finish();
            }

            // Step 2: pages, sections and fields.
            var withStatus = answers[1].Contains("status", StringComparison.OrdinalIgnoreCase);
            Add(AiDraftItemKind.AddPage, "add-visit", "Where a field partner records a visit.",
                new PageProposal(null, "Add Visit", "site-visits/add", "SiteVisit", null, true, 1, "visits"));
            Add(AiDraftItemKind.AddSection, "visit-details", "The facts of one visit.",
                new SectionProposal(null, "add-visit", "Visit details", "SiteVisit", null, 1, null));
            var order = 0;
            Field("visit-details", "Apartment", "ApartmentId", "Number", true);
            Field("visit-details", "Visit date", "VisitDate", "Date", true);
            if (withStatus) Field("visit-details", "Status", "Status", "DropDown", false, """["Planned","Done"]""");
            Field("visit-details", "Notes", "Notes", "TextArea", false);
            Add(AiDraftItemKind.AddSection, "visit-photos", "Photos taken on the visit.",
                new SectionProposal(null, "add-visit", "Photos", "SiteVisit", null, 2, null));
            order = 0;
            Field("visit-photos", "Photos", "Photos", "ImageUpload", false);
            Add(AiDraftItemKind.AddPage, "my-visits", "Where a person reads their visits.",
                new PageProposal(null, "My Visits", "site-visits/list", "SiteVisit", null, true, 2, "visits"));
            Add(AiDraftItemKind.AddSection, "visit-list", "The visits, one row each.",
                new SectionProposal(null, "my-visits", "Visit list", "SiteVisit", null, 1, null));
            order = 0;
            Field("visit-list", "Apartment", "ApartmentId", "Number", false);
            Field("visit-list", "Visit date", "VisitDate", "Date", false);
            if (withStatus) Field("visit-list", "Status", "Status", "Label", false);
            Field("visit-list", "Notes", "Notes", "Label", false);
            if (answers.Count == 2)
            {
                result.Summary = "I made two pages and their sections.";
                result.Question = "Where should it appear in the app menu?";
                result.Choices.Add(ctx.MenuCategory is null ? "As its own menu" : $"Under {ctx.MenuCategory.Name}");
                result.Choices.Add("Make a new category");
                return Finish();
            }

            // Step 3: menus.
            var newCategory = answers[2].Contains("new category", StringComparison.OrdinalIgnoreCase) || ctx.MenuCategory is null;
            int? parentId = newCategory ? null : ctx.MenuCategory!.Id;
            string? parentRef = null;
            if (newCategory)
            {
                parentRef = "visits-category";
                Add(AiDraftItemKind.AddMenuItem, parentRef, "A group for the visit menus.",
                    new MenuItemProposal("Site Visits", null, "Mobile", null, null, null, null, null, 90, null, null, "Category"));
            }
            Add(AiDraftItemKind.AddMenuItem, "add-visit-menu", "Opens Add Visit.",
                new MenuItemProposal("Add Visit", "site-visits/add", "Mobile", parentId, null, null, "add-visit", null, 91, parentRef, "visits"));
            Add(AiDraftItemKind.AddMenuItem, "my-visits-menu", "Opens My Visits.",
                new MenuItemProposal("My Visits", "site-visits/list", "Mobile", parentId, null, null, "my-visits", null, 92, parentRef, "visits"));
            if (answers.Count == 3)
            {
                result.Summary = "I added two menus" + (newCategory ? " in a new category." : $" under {ctx.MenuCategory!.Name}.");
                result.Question = "Last question: who can do what?";
                result.Choices.AddRange(["Field Partner adds and reads, Owner reads", "Owner can edit too"]);
                return Finish();
            }

            // Step 4: who may open it.
            var ownerEdits = answers[3].Contains("edit", StringComparison.OrdinalIgnoreCase);
            var missing = new List<string>();
            if (ctx.FieldPartnerRoleKey is { } fp)
                Add(AiDraftItemKind.GrantRoleAccess, null, "Field partners record and read visits.", new RoleAccessProposal(fp, null, "visits", null, null, true));
            else missing.Add("Field Partner");
            if (ctx.OwnerRoleKey is { } owner)
                Add(AiDraftItemKind.GrantRoleAccess, null, "Owners read the visits.", new RoleAccessProposal(owner, null, "visits", null, "my-visits", ownerEdits));
            else missing.Add("Owner");

            var notes = new List<string>();
            if (missing.Count > 0) notes.Add($"The product has no {string.Join(" or ", missing)} role, so I gave that access to nobody.");
            if (!ctx.HasEntity("SiteVisit")) notes.Add("A SiteVisit entity has to be made in the code builder before visits can be saved.");
            result.Summary = "That is everything. Nothing is saved yet: review the cards, then accept." + (notes.Count > 0 ? " " + string.Join(" ", notes) : "");
            return Finish();

            void Field(string section, string label, string property, string type, bool required, string? options = null) =>
                Add(AiDraftItemKind.AddField, null, $"{label} of the visit.",
                    new FieldProposal(null, section, label, property, type, required, null, null, options, null, ++order, 12));

            Task<AiWriteResult> Finish()
            {
                result.Items.AddRange(items);
                return Task.FromResult(result);
            }
        }

        /// <summary>What the script needs from the product metadata.</summary>
        private sealed record MenuRef(int Id, string Name);

        private sealed class Context
        {
            public int NextFeatureOrder { get; private set; } = 10;
            public MenuRef? MenuCategory { get; private set; }
            public string? FieldPartnerRoleKey { get; private set; }
            public string? OwnerRoleKey { get; private set; }
            private HashSet<string> _entities = new(StringComparer.OrdinalIgnoreCase);

            public bool HasEntity(string name) => _entities.Contains(name);

            public static Context Read(string json)
            {
                var c = new Context();
                using var doc = JsonDocument.Parse(string.IsNullOrWhiteSpace(json) ? "{}" : json);
                var root = doc.RootElement;
                if (root.TryGetProperty("features", out var features))
                    c.NextFeatureOrder = features.EnumerateArray().Select(f => f.TryGetProperty("order", out var o) && o.TryGetInt32(out var n) ? n : 0).DefaultIfEmpty(0).Max() + 10;
                if (root.TryGetProperty("menus", out var menus))
                {
                    // A Mobile category that holds menus: where "My Tasks" style items live. Prefer one named for a field partner.
                    var categories = menus.EnumerateArray()
                        .Where(m => Str(m, "type") == "Category" && Str(m, "platform") == "Mobile" && m.TryGetProperty("id", out _))
                        .Select(m => (Id: m.GetProperty("id").GetInt32(), Name: Str(m, "name") ?? ""))
                        .ToList();
                    var chosen = categories.FirstOrDefault(x => x.Name.Replace(" ", "").Contains("FieldPartner", StringComparison.OrdinalIgnoreCase));
                    if (chosen.Name.Length == 0 && categories.Count > 0) chosen = categories[0];
                    if (chosen.Name.Length > 0) c.MenuCategory = new MenuRef(chosen.Id, chosen.Name);
                }
                if (root.TryGetProperty("roles", out var roles))
                {
                    var keys = roles.EnumerateArray().Select(r => Str(r, "roleKey")).Where(k => k is not null).Select(k => k!).ToList();
                    c.FieldPartnerRoleKey = keys.FirstOrDefault(k => k.Contains("FieldPartner", StringComparison.OrdinalIgnoreCase));
                    c.OwnerRoleKey = keys.FirstOrDefault(k => k.Contains("ApartmentPartner", StringComparison.OrdinalIgnoreCase))
                                     ?? keys.FirstOrDefault(k => k.Contains("Owner", StringComparison.OrdinalIgnoreCase));
                }
                if (root.TryGetProperty("entities", out var entities))
                    c._entities = entities.EnumerateArray().Select(e => Str(e, "name")).Where(n => n is not null).Select(n => n!).ToHashSet(StringComparer.OrdinalIgnoreCase);
                return c;
            }

            private static string? Str(JsonElement e, string name) =>
                e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
        }
    }
}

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

        private static readonly string[] Starters =
        [
            "Admin sees apartment changes and marks them reviewed",
            "Admin sets a Field Partner's type (Standard or Trusted)",
            "Add a Site Visits feature for field partners"
        ];

        public Task<AiWriteResult> Write(AiWriteRequest request, Func<IReadOnlyList<AiDraftItem>, DraftPlan> check, CancellationToken ct = default)
        {
            var result = new AiWriteResult { Model = "stand-in (scripted, no AI model)" };
            var users = (request.History ?? [new AiChatTurn("user", request.Ask)]).Where(t => t.Role == "user").Select(t => t.Text).ToList();

            // The script starts at the first message that names one of the three examples; the answers come after it.
            static int Kind(string t) =>
                t.Contains("apartment", StringComparison.OrdinalIgnoreCase) && t.Contains("change", StringComparison.OrdinalIgnoreCase) ? 1
                : t.Contains("trusted", StringComparison.OrdinalIgnoreCase) || (t.Contains("type", StringComparison.OrdinalIgnoreCase) && t.Contains("partner", StringComparison.OrdinalIgnoreCase)) ? 2
                : t.Contains("visit", StringComparison.OrdinalIgnoreCase) ? 3 : 0;
            var start = users.FindIndex(t => Kind(t) != 0);
            if (start < 0)
            {
                result.Question = "I am the stand-in assistant (no AI key is set), so I know three examples only. Which one shall we do?";
                result.Choices.AddRange(Starters);
                return Task.FromResult(result);
            }
            var kind = Kind(users[start]);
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

            if (kind == 1) return ApartmentChanges();
            if (kind == 2) return PartnerType();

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

            Task<AiWriteResult> ApartmentChanges()
            {
                if (answers.Count == 0)
                {
                    result.Question = "Which apartment changes should need your attention?";
                    result.Choices.AddRange(["Every edit by a field partner, until I mark it reviewed", "Only edits to price and availability"]);
                    return Finish();
                }
                Add(AiDraftItemKind.AddFeature, "changes", "A place for the apartment change log.",
                    new FeatureProposal("Apartment changes", "apartment-changes", "Apartment changes", "What field partners changed on apartments.", "List", "admin/apartment-changes", "changes-page", ctx.NextFeatureOrder, true));
                Add(AiDraftItemKind.AddPage, "changes-page", "The admin's list of changes.",
                    new PageProposal(null, "Apartment changes", "admin/apartment-changes", "ApartmentChange", null, true, 1, "changes"));
                Add(AiDraftItemKind.AddSection, "changes-list", "One row per change.",
                    new SectionProposal(null, "changes-page", "Changes to review", "ApartmentChange", null, 1, 8));
                var order = 0;
                void Col(string label, string property, string type = "TextBox") =>
                    Add(AiDraftItemKind.AddField, null, $"Column: {label}.",
                        new FieldProposal(null, "changes-list", label, property, type, false, null, null, null, null, ++order, 12));
                Col("Apartment", "apartmentName");
                Col("What changed", "summary");
                Col("Changed by", "changedByName");
                Col("Role", "changedByRole");
                Col("When", "changedAt", "DateTime");
                Add(AiDraftItemKind.SetWorkflow, null, "Loads the changes that need attention and lets the admin mark one reviewed.",
                    new WorkflowProposal("section", null, "changes-list", JsonSerializer.Serialize(new
                    {
                        events = new { OnLoad = new object[] { new { action = "callApi", url = "/api/product/konnet/apartment-changes?status=attention", httpMethod = "GET", bindAs = "list" } } },
                        rowActions = new object[] { new { key = "review", label = "Mark reviewed", style = "success", httpMethod = "POST", url = "/api/product/konnet/apartment-changes/{{Row.id}}/review" } },
                        list = new { search = true, emptyText = "Nothing needs your attention" },
                        section = new { cssClass = "konnet-admin konnet-panel" }
                    })));
                if (answers.Count == 1)
                {
                    result.Summary = "I made an Apartment changes page for admins with a Mark reviewed button on each row.";
                    result.Question = "Where should it appear in the Admin menu?";
                    result.Choices.Add(ctx.PortalCategory is null ? "As its own menu" : $"Under {ctx.PortalCategory.Name}");
                    return Finish();
                }
                Add(AiDraftItemKind.AddMenuItem, "changes-menu", "Opens the change list.",
                    new MenuItemProposal("Apartment changes", "admin/apartment-changes", "Portal", ctx.PortalCategory?.Id, null, null, "changes-page", null, 95, null, "changes"));
                if (answers.Count == 2)
                {
                    result.Summary = "I added the menu.";
                    result.Question = "Who can open it?";
                    result.Choices.Add("Admin only");
                    return Finish();
                }
                var notes = new List<string>();
                if (ctx.AdminRoleKey is { } admin)
                    Add(AiDraftItemKind.GrantRoleAccess, null, "Admins review changes.", new RoleAccessProposal(admin, null, "changes", null, null, true));
                else notes.Add("The product has no Admin role, so nobody can open it yet.");
                result.Summary = "That is everything. Nothing is saved yet: review the cards, then accept. It needs the apartment changes endpoints (API PR 97) on the Product API." + (notes.Count > 0 ? " " + string.Join(" ", notes) : "");
                return Finish();
            }

            Task<AiWriteResult> PartnerType()
            {
                var section = ctx.PartnerListSection;
                if (section is null)
                {
                    result.Question = "I could not find the Admin field partner list in this product, so I cannot add a type to it.";
                    return Finish();
                }
                if (answers.Count == 0)
                {
                    result.Question = "What can a Trusted field partner do that a Standard one cannot?";
                    result.Choices.AddRange(["List apartments without admin approval", "Nothing yet, only mark the type"]);
                    return Finish();
                }
                Add(AiDraftItemKind.AddField, null, "Shows each partner's type in the Admin list.",
                    new FieldProposal(section.Id, null, "Type", "partnerType", "TextBox", false, null, null, null, null, 90, 12));
                var rowActions = section.RowActions.ToList();
                rowActions.Add(new { key = "make-trusted", label = "Make Trusted", style = "success", httpMethod = "PUT", url = "/api/product/FieldPartner/{{Row.id}}/type", body = new { partnerType = "Trusted" }, hideWhen = new { partnerType = "Trusted" } });
                rowActions.Add(new { key = "make-standard", label = "Make Standard", httpMethod = "PUT", url = "/api/product/FieldPartner/{{Row.id}}/type", body = new { partnerType = "Standard" }, hideWhen = new { partnerType = "Standard" }, confirm = "Make this partner Standard?" });
                Add(AiDraftItemKind.SetWorkflow, null, "Adds the two buttons to the partner list; the rest of its workflow stays as it is.",
                    new WorkflowProposal("section", section.Id, null, section.WithRowActions(rowActions)));
                if (answers.Count == 1)
                {
                    result.Summary = "I added a Type column and Make Trusted / Make Standard buttons to the Admin field partner list. It needs the partner type endpoint (API PR 96) on the Product API."
                        + (answers[0].Contains("without", StringComparison.OrdinalIgnoreCase) ? " Trusted partners skipping approval is done by the API, not by this change." : "");
                    result.Question = "Apartments from Standard partners now wait for approval. Add an Admin screen to approve or reject them?";
                    result.Choices.AddRange(["Yes, add an Approve apartments screen", "No, not now"]);
                    return Finish();
                }

                if (answers[1].Contains("no", StringComparison.OrdinalIgnoreCase) && !answers[1].Contains("yes", StringComparison.OrdinalIgnoreCase))
                {
                    result.Summary = "Done. Note that apartments from Standard partners will wait for approval with no screen to approve them.";
                    return Finish();
                }

                Add(AiDraftItemKind.AddFeature, "approval", "A home for the apartment approval screen.",
                    new FeatureProposal("Apartment approval", "apartment-approval", "Apartment approval", "Apartments waiting for an admin.", "List", "admin/apartment-approval", "approval-page", ctx.NextFeatureOrder, true));
                Add(AiDraftItemKind.AddPage, "approval-page", "Lists apartments waiting for approval.",
                    new PageProposal(null, "Approve apartments", "admin/apartment-approval", "Apartments", null, true, 1, "approval"));
                Add(AiDraftItemKind.AddSection, "approval-list", "One row per waiting apartment.",
                    new SectionProposal(null, "approval-page", "Waiting for approval", "Apartments", null, 1, 8));
                var col = 0;
                void Column(string label, string property) =>
                    Add(AiDraftItemKind.AddField, null, $"Column: {label}.",
                        new FieldProposal(null, "approval-list", label, property, "TextBox", false, null, null, null, null, ++col, 12));
                Column("Apartment", "apartmentName");
                Column("City", "city");
                Column("Contact", "contactPerson");
                Column("Phone", "contactNumber");
                // The server answers 400 to a POST with a JSON content type and no body, so both buttons send an empty object.
                Add(AiDraftItemKind.SetWorkflow, null, "Loads the waiting apartments; Approve and Reject send an empty JSON body.",
                    new WorkflowProposal("section", null, "approval-list", JsonSerializer.Serialize(new
                    {
                        events = new { OnLoad = new object[] { new { action = "callApi", url = "/api/product/Apartments/pending", httpMethod = "GET", bindAs = "list" } } },
                        rowActions = new object[]
                        {
                            new { key = "approve", label = "Approve", style = "success", httpMethod = "POST", url = "/api/product/Apartments/{{Row.id}}/approve", body = new { } },
                            new { key = "reject", label = "Reject", style = "danger", httpMethod = "POST", url = "/api/product/Apartments/{{Row.id}}/reject", body = new { }, confirm = "Reject this apartment?" }
                        },
                        list = new { search = true, emptyText = "No apartments waiting for approval" },
                        section = new { cssClass = "konnet-admin konnet-panel" }
                    })));
                if (answers.Count == 2)
                {
                    result.Summary = "I made an Approve apartments page with Approve and Reject on each row.";
                    result.Question = "Where should it appear in the Admin menu?";
                    result.Choices.Add(ctx.PortalCategory is null ? "As its own menu" : $"Under {ctx.PortalCategory.Name}");
                    return Finish();
                }
                Add(AiDraftItemKind.AddMenuItem, "approval-menu", "Opens the approval list.",
                    new MenuItemProposal("Approve apartments", "admin/apartment-approval", "Portal", ctx.PortalCategory?.Id, null, null, "approval-page", null, 96, null, "approval"));
                if (ctx.AdminRoleKey is { } adminKey)
                    Add(AiDraftItemKind.GrantRoleAccess, null, "Admins approve apartments.", new RoleAccessProposal(adminKey, null, "approval", null, null, true));
                result.Summary = "That is everything. Nothing is saved yet: review the cards, then accept. It needs the apartment approval endpoints (API PR 96) on the Product API.";
                return Finish();
            }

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

        /// <summary>An existing list section whose workflow the script extends: its id, and its rowActions as plain objects.</summary>
        private sealed class ListSection(int id, JsonElement workflow)
        {
            public int Id { get; } = id;
            public IEnumerable<object> RowActions => workflow.TryGetProperty("rowActions", out var ra) && ra.ValueKind == JsonValueKind.Array
                ? ra.EnumerateArray().Select(x => (object)x.Clone()) : [];

            /// <summary>The existing workflow with its rowActions replaced; everything else is kept as it was.</summary>
            public string WithRowActions(IEnumerable<object> rowActions)
            {
                var node = System.Text.Json.Nodes.JsonNode.Parse(workflow.GetRawText())!.AsObject();
                node["rowActions"] = System.Text.Json.Nodes.JsonNode.Parse(JsonSerializer.Serialize(rowActions));
                return node.ToJsonString();
            }
        }

        private sealed class Context
        {
            public int NextFeatureOrder { get; private set; } = 10;
            public MenuRef? MenuCategory { get; private set; }
            public MenuRef? PortalCategory { get; private set; }
            public string? AdminRoleKey { get; private set; }
            public ListSection? PartnerListSection { get; private set; }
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
                    if (string.IsNullOrEmpty(chosen.Name) && categories.Count > 0) chosen = categories[0];
                    if (!string.IsNullOrEmpty(chosen.Name)) c.MenuCategory = new MenuRef(chosen.Id, chosen.Name);
                }
                if (root.TryGetProperty("menus", out var menus2))
                {
                    var portal = menus2.EnumerateArray()
                        .Where(m => Str(m, "type") == "Category" && Str(m, "platform") == "Portal" && m.TryGetProperty("id", out _))
                        .Select(m => new MenuRef(m.GetProperty("id").GetInt32(), Str(m, "name") ?? "")).ToList();
                    c.PortalCategory = portal.FirstOrDefault(x => x.Name.Contains("Admin", StringComparison.OrdinalIgnoreCase)) ?? portal.FirstOrDefault();
                }
                if (root.TryGetProperty("sections", out var sections))
                {
                    foreach (var sec in sections.EnumerateArray())
                    {
                        if (Str(sec, "workflowJson") is not { Length: > 0 } wf || !wf.Contains("\"/api/product/konnet/partners\"", StringComparison.OrdinalIgnoreCase)) continue;
                        using var doc2 = JsonDocument.Parse(wf);
                        c.PartnerListSection = new ListSection(sec.GetProperty("id").GetInt32(), doc2.RootElement.Clone());
                        break;
                    }
                }
                if (root.TryGetProperty("roles", out var roles))
                {
                    var keys = roles.EnumerateArray().Select(r => Str(r, "roleKey")).Where(k => k is not null).Select(k => k!).ToList();
                    c.AdminRoleKey = keys.FirstOrDefault(k => k.Equals("Admin", StringComparison.OrdinalIgnoreCase));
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

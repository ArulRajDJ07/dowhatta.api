using System.Text.Json;
using DoWhatta.API.Studio;
using DoWhatta.API.Studio.AiBuilder;
using DoWhatta.API.Studio.Publishing.Models;
using DoWhatta.API.Studio.Publishing.Services;
using DoWhatta.API.Studio.Publishing.Validation;
using DoWhatta.Platform.Core.Common;
using DoWhatta.Platform.Entities;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;
using Xunit;

namespace DoWhatta.API.Platform.Tests
{
    /// <summary>
    /// The design chat with its scripted stand-in: the conversation asks its questions in order, the proposal grows each turn, and every
    /// proposal passes the real draft planner and publish validator against a small Konnet-like product.
    /// </summary>
    public class DesignChatTests
    {
        private static ApplicationContextSnapshotPayload Konnet() => new()
        {
            Product = new Product { Id = 1, OrganizationID = 1, Name = "Konnet", Code = "KONNET" },
            Features = [new ProductFeature { Id = 1, ProductId = 1, FeatureName = "Field Partner Tasks", FeatureCode = "tasks", FeatureOrder = 50, DefaultPageId = 10, IsActive = true }],
            Pages = [new FeaturePage { Id = 10, ProductFeatureId = 1, PageTitle = "Tasks", Slug = "tasks", EntityName = "PartnerTask", IsActive = true }],
            Sections =
            [
                new PageSection { Id = 100, FeaturePageId = 10, PageTitle = "Task list", EntityName = "PartnerTask", IsActive = true },
                new PageSection
                {
                    Id = 101, FeaturePageId = 10, PageTitle = "Partners", EntityName = "FieldPartner", IsActive = true,
                    WorkflowJson = """{"events":{"OnLoad":[{"action":"callApi","url":"/api/product/konnet/partners","httpMethod":"GET","bindAs":"list"}]},"list":{"search":true}}"""
                }
            ],
            Navigation =
            [
                new ProductNavigation { Id = 4, ProductId = 1, Platform = NavigationPlatform.Portal, NavigationType = NavigationType.Category, Name = "Admin", IsActive = true, IsVisible = true },
                new ProductNavigation { Id = 5, ProductId = 1, Platform = NavigationPlatform.Mobile, NavigationType = NavigationType.Category, Name = "Field Partner", IsActive = true, IsVisible = true },
                new ProductNavigation { Id = 6, ProductId = 1, Platform = NavigationPlatform.Mobile, ParentId = 5, NavigationType = NavigationType.Menu, Name = "Tasks", Route = "tasks", FeaturePageId = 10, ProductFeatureId = 1, IsActive = true, IsVisible = true }
            ],
            Roles =
            [
                new ProductRole { Id = 1, ProductId = 1, RoleKey = "FieldPartner", Name = "Field Partner" },
                new ProductRole { Id = 2, ProductId = 1, RoleKey = "ApartmentPartner", Name = "Apartment Partner" },
                new ProductRole { Id = 3, ProductId = 1, RoleKey = "Admin", Name = "Admin" }
            ],
            RoleAccess = [new ProductRoleAccess { Id = 1, ProductRoleId = 1, ProductFeatureId = 1 }]
        };

        private sealed class Builder(ApplicationContextSnapshotPayload payload) : IApplicationContextSnapshotBuilder
        {
            public Task<ApplicationContextSnapshotPayload> Build(int productId, CancellationToken ct = default) => Task.FromResult(payload);
        }

        private sealed class Caller : IUserContextProvider
        {
            public Dictionary<string, StringValues> Headers => new();
            public UserIdentity GetUserIdentity() => new(7, null);
            public long? OrganizationId => 1;
            public string? CorrelationId => null;
        }

        private sealed class Open : IStudioProductAccess
        {
            public Task EnsureAsync(int productId, CancellationToken ct = default) => Task.CompletedTask;
        }

        private sealed class NoKey : IAiDraftWriter
        {
            public bool IsConfigured => false;
            public Task<AiWriteResult> Write(AiWriteRequest request, Func<IReadOnlyList<AiDraftItem>, DraftPlan> check, CancellationToken ct = default) => throw new NotSupportedException();
        }

        private static DesignChatService Service(ApplicationContextSnapshotPayload? payload = null, IAiDraftWriter? writer = null) => new(
            writer ?? new ScriptedDraftWriter(), new Builder(payload ?? Konnet()), new DraftPlanner(new PublishValidator()), null!, new Caller(), new Open(),
            Options.Create(new AiBuilderSettings { ChatMessagesPerHour = 1000 }), NullLogger<DesignChatService>.Instance);

        private static DesignChatRequest Say(params string[] userMessages)
        {
            // The client sends the conversation back each turn; assistant turns are only context for the stand-in.
            var request = new DesignChatRequest();
            foreach (var m in userMessages)
            {
                if (request.Messages.Count > 0) request.Messages.Add(new DesignChatMessage { Role = "assistant", Text = "ok" });
                request.Messages.Add(new DesignChatMessage { Role = "user", Text = m });
            }
            return request;
        }

        private static readonly string[] Script =
        [
            "Konnet: add a Site Visits feature for field partners",
            "Field Partners add them, Owners read them",
            "Same, plus a status (Planned, Done)",
            "Under Field Partner",
            "Field Partner adds and reads, Owner reads"
        ];

        [Fact]
        public async Task The_stand_in_asks_the_questions_in_order_and_the_proposal_grows()
        {
            var service = Service();
            var counts = new List<int>();
            var questions = new List<string?>();
            for (var turn = 1; turn <= Script.Length; turn++)
            {
                var response = await service.Message(1, Say(Script.Take(turn).ToArray()));
                Assert.Equal("ok", response.Status);
                Assert.Equal("standin", response.Provider);
                counts.Add(response.Proposal?.Items.Count ?? 0);
                questions.Add(response.Question?.Text);
                if (response.Proposal is { } p) Assert.Empty(p.Validation.Errors);
            }

            Assert.Equal(["Who will use Site Visits?", "What should one visit record?", "Where should it appear in the app menu?", "Last question: who can do what?", null], questions);
            Assert.Equal(0, counts[0]);
            Assert.Equal(1, counts[1]);                                   // the feature
            Assert.True(counts[2] > counts[1] && counts[3] > counts[2] && counts[4] > counts[3]);
        }

        [Fact]
        public async Task The_final_proposal_names_parents_and_uses_an_existing_menu_category_and_roles()
        {
            var response = await Service().Message(1, Say(Script));
            var items = response.Proposal!.Items;

            Assert.Equal(AiDraftItemKind.AddFeature, items[0].Kind);
            Assert.Equal("Site Visits", items[0].DisplayName);
            Assert.Equal(60, JsonSerializer.Deserialize<FeatureProposal>(items[0].Payload.GetRawText(), DraftJson.Options)!.DisplayOrder); // after Konnet's 50

            var page = items.First(i => i.Ref == "add-visit");
            Assert.Equal(new DesignChatParent("feature", "visits", null), page.Parent);
            var field = items.First(i => i.Kind == AiDraftItemKind.AddField && i.DisplayName == "Status");
            Assert.Equal(new DesignChatParent("section", "visit-details", null), field.Parent);

            var menu = items.First(i => i.Ref == "my-visits-menu");
            Assert.Equal(new DesignChatParent("menu", null, 5), menu.Parent);        // the existing "Field Partner" category
            Assert.DoesNotContain(items, i => i.Ref == "visits-category");

            var access = items.Where(i => i.Kind == AiDraftItemKind.GrantRoleAccess).ToList();
            Assert.Equal(2, access.Count);
            Assert.Contains("SiteVisit entity", response.Reply);                       // not in the code builder: said so
            Assert.Contains(response.Proposal.Validation.Warnings, w => w.Code == "DRAFT_ENTITY_UNKNOWN");
        }

        [Fact]
        public async Task Apartment_changes_example_proposes_a_list_page_with_a_review_button_and_no_entity_warnings()
        {
            var response = await Service().Message(1, Say(
                "Admin sees apartment changes and marks them reviewed", "Every edit by a field partner, until I mark it reviewed", "Under Admin", "Admin only"));
            var proposal = response.Proposal!;
            Assert.Empty(proposal.Validation.Errors);
            Assert.DoesNotContain(proposal.Validation.Warnings, w => w.Code is "DRAFT_ENTITY_UNKNOWN" or "DRAFT_FIELD_UNBOUND");
            var workflow = proposal.Items.Single(i => i.Kind == AiDraftItemKind.SetWorkflow).Payload.GetProperty("workflowJson").GetString()!;
            Assert.Contains("/api/product/konnet/apartment-changes/{{Row.id}}/review", workflow);
            Assert.Contains(proposal.Items, i => i.Kind == AiDraftItemKind.AddField && i.Payload.GetProperty("entityFieldName").GetString() == "summary");
            Assert.Equal(new DesignChatParent("menu", null, 4), proposal.Items.Single(i => i.Kind == AiDraftItemKind.AddMenuItem).Parent);
            Assert.Contains(proposal.Items, i => i.Kind == AiDraftItemKind.GrantRoleAccess);
        }

        [Fact]
        public async Task Partner_type_example_extends_the_existing_partner_list_and_keeps_its_workflow()
        {
            var response = await Service().Message(1, Say(
                "Admin sets a Field Partner's type", "List apartments without admin approval"));
            var proposal = response.Proposal!;
            Assert.Empty(proposal.Validation.Errors);
            var workflow = proposal.Items.Single(i => i.Kind == AiDraftItemKind.SetWorkflow).Payload.GetProperty("workflowJson").GetString()!;
            Assert.Contains("/api/product/konnet/partners", workflow);            // the existing OnLoad is kept
            Assert.Contains("/api/product/FieldPartner/{{Row.id}}/type", workflow);
            Assert.Contains("\"partnerType\":\"Trusted\"", workflow);
            Assert.Equal(101, proposal.Items.Single(i => i.Kind == AiDraftItemKind.AddField).Payload.GetProperty("sectionId").GetInt32());
        }

        [Fact]
        public async Task Partner_type_example_goes_on_to_the_apartment_approval_screen_with_empty_json_bodies()
        {
            var response = await Service().Message(1, Say(
                "Admin sets a Field Partner's type", "List apartments without admin approval", "Yes, add an Approve apartments screen", "Under Admin"));
            var proposal = response.Proposal!;
            Assert.Empty(proposal.Validation.Errors);
            Assert.DoesNotContain(proposal.Validation.Warnings, w => w.Code is "DRAFT_ENTITY_UNKNOWN" or "DRAFT_FIELD_UNBOUND");
            var approval = proposal.Items.Where(i => i.Kind == AiDraftItemKind.SetWorkflow)
                .Select(i => i.Payload.GetProperty("workflowJson").GetString()!).Single(w => w.Contains("Apartments/pending"));
            Assert.Contains("/api/product/Apartments/{{Row.id}}/approve\",\"body\":{}", approval);
            Assert.Contains("/api/product/Apartments/{{Row.id}}/reject\",\"body\":{}", approval);
            Assert.Contains(proposal.Items, i => i.Kind == AiDraftItemKind.AddMenuItem && i.DisplayName == "Approve apartments");
        }

        [Fact]
        public async Task A_product_without_a_mobile_menu_category_still_chats()
        {
            var payload = Konnet();
            payload.Navigation.RemoveAll(n => n.Platform == NavigationPlatform.Mobile);
            var response = await Service(payload).Message(1, Say(Script.Take(4).ToArray()));
            Assert.Equal("ok", response.Status);
            Assert.Contains(response.Proposal!.Items, i => i.Ref == "visits-category"); // no category to reuse, so it proposes one
        }

        [Fact]
        public async Task A_new_category_is_proposed_when_the_person_asks_for_one()
        {
            var script = Script.ToArray();
            script[3] = "Make a new category";
            var items = (await Service().Message(1, Say(script))).Proposal!.Items;
            var category = items.Single(i => i.Ref == "visits-category");
            Assert.Equal(new DesignChatParent("menu", "visits-category", null), items.First(i => i.Ref == "add-visit-menu").Parent);
            Assert.Equal(AiDraftItemKind.AddMenuItem, category.Kind);
        }

        [Fact]
        public async Task An_unknown_ask_gets_one_question_and_no_proposal()
        {
            var response = await Service().Message(1, Say("Build me a payroll module"));
            Assert.Null(response.Proposal);
            Assert.NotNull(response.Question);
            Assert.Contains("stand-in", response.Question!.Text);
        }

        [Fact]
        public async Task Without_an_ai_provider_the_chat_says_it_is_unavailable()
        {
            var response = await Service(writer: new NoKey()).Message(1, Say("hello"));
            Assert.Equal("unavailable", response.Status);
            Assert.Null(response.Proposal);
        }

        [Fact]
        public async Task A_conversation_must_end_with_the_persons_message()
        {
            var request = Say("hello");
            request.Messages.Add(new DesignChatMessage { Role = "assistant", Text = "hi" });
            await Assert.ThrowsAsync<System.ComponentModel.DataAnnotations.ValidationException>(() => Service().Message(1, request));
        }

        private static AiDraftItem Item(int sequence, AiDraftItemKind kind, string? reference, object payload) => new()
        {
            Sequence = sequence, Kind = kind, Ref = reference, PayloadJson = JsonSerializer.Serialize(payload, DraftJson.Options)
        };

        [Fact]
        public void Role_access_to_a_role_the_product_does_not_have_is_an_error()
        {
            var plan = new DraftPlanner(new PublishValidator()).Plan(1, Konnet(),
            [
                Item(1, AiDraftItemKind.AddFeature, "f", new FeatureProposal("Visits", "visits", null, null, null, null, null, 60, true)),
                Item(2, AiDraftItemKind.GrantRoleAccess, null, new RoleAccessProposal("Nobody", null, "f", null, null, false))
            ]);
            Assert.Contains(plan.Errors, e => e.Code == "DRAFT_ROLE_UNKNOWN" && e.Path == "item:2");
        }

        [Fact]
        public void A_feature_code_already_in_use_is_an_error()
        {
            var plan = new DraftPlanner(new PublishValidator()).Plan(1, Konnet(),
                [Item(1, AiDraftItemKind.AddFeature, "f", new FeatureProposal("Tasks again", "tasks", null, null, null, null, null, 60, true))]);
            Assert.Contains(plan.Errors, e => e.Code == "FEATURE_CODE_DUPLICATE");
        }

        [Fact]
        public void A_page_cannot_refer_to_a_feature_that_comes_later()
        {
            var plan = new DraftPlanner(new PublishValidator()).Plan(1, Konnet(),
            [
                Item(1, AiDraftItemKind.AddPage, "p", new PageProposal(null, "Add", "visits/add", "SiteVisit", null, true, 1, "f")),
                Item(2, AiDraftItemKind.AddFeature, "f", new FeatureProposal("Visits", "visits", null, null, null, null, null, 60, true))
            ]);
            Assert.Contains(plan.Errors, e => e.Code == "DRAFT_REF_UNKNOWN" && e.Path == "item:1");
        }

        [Fact]
        public void Every_proposal_item_has_a_display_name()
        {
            var item = DesignChatService.ToItem(new AiDraftItem
            {
                Sequence = 3, Kind = AiDraftItemKind.AddEntityProperty,
                PayloadJson = """{"entityName":"Apartments","propertyName":"Floor","propertyType":"int","isRequired":false,"maxLength":null}"""
            });
            Assert.Equal("Apartments.Floor", item.DisplayName);
        }

        [Fact]
        public void The_models_tool_definitions_build()
        {
            // Strict tool schemas are built once, when the writer type loads; a mistake in one would fail the first real chat.
            System.Runtime.CompilerServices.RuntimeHelpers.RunClassConstructor(typeof(ClaudeDraftWriter).TypeHandle);
        }

        [Fact]
        public void New_draft_kinds_are_stored_as_numbers_after_the_old_ones()
        {
            Assert.Equal(7, (int)AiDraftItemKind.AddEntityProperty);
            Assert.Equal(8, (int)AiDraftItemKind.AddFeature);
            Assert.Equal(9, (int)AiDraftItemKind.GrantRoleAccess);
        }
    }
}

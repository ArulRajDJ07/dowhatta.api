/* Konnet draft metadata (PlatformDB): brand approval for Admin, and the campaign screens of the deck's slide 8
   (Promote Brand choice, Promotion Requests, Campaign Details with Accept / Negotiate / Reject).
   Data only, no schema change. Drafts only: nothing is published. Idempotent (natural keys), one transaction, undo at the end.
   Needs the API of the "brand approval and campaign replies" PR (brand/pending, brand/{id}/approve|reject,
   promotionpost/requests, {id}/details, {id}/replies, {id}/reply). The reply endpoints need the PromotionReply table
   (docs/campaign-replies), which is NOT applied yet: until it is, Campaign Details loads but a reply fails.

   1. Admin "Approvals" page (admin/approvals, section "Pending approvals"): loads GET brand/pending, one card per brand
      with Approve and Reject row actions (Reject asks first), as Approve Partners does for field partners.
   2. Promote Brand (page promote/choose, tiles): Book Event opens promote (apartments), Post Promotion Request opens promote/post.
      The Brand Partner's "Promote" menu item opens it.
   3. Promotion Requests (promote/requests): loads GET promotionpost/requests (what the caller may see, with their own answer);
      a tap opens Campaign Details. The Apartment Partner may open it and gets a "Requests" menu item.
   4. Campaign Details (page promote/requests/{id}): the campaign, the conversation, and "Your reply" (
      three buttons Accept / Negotiate / Reject, an apartment drop-down, a message). What shows depends on the "Access" the API
      returns: an apartment partner replies, the post's brand comments, anyone else only reads. Needs the web change that draws a
      choice with CssClass "higgs-actions" as buttons (dowhatta.web PR of this thread); an older web shows it as a plain list. */
SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;

DECLARE @ProductId int = (SELECT Id FROM dbo.Product WHERE Code = 'KONNET' AND IsDeleted = 0);
IF @ProductId IS NULL THROW 50001, 'No live product with code KONNET', 1;
DECLARE @Now datetimeoffset = SYSDATETIMEOFFSET();
DECLARE @FeatureId int = (SELECT Id FROM dbo.ProductFeature WHERE ProductId = @ProductId AND FeatureCode = 'brand-promotion' AND IsDeleted = 0);
IF @FeatureId IS NULL THROW 50002, 'Feature brand-promotion not found', 1;
DECLARE @RequestsPage int = (SELECT Id FROM dbo.FeaturePage WHERE ProductFeatureId = @FeatureId AND Slug = 'promote/requests' AND IsDeleted = 0);
IF @RequestsPage IS NULL THROW 50003, 'Page promote/requests not found', 1;
DECLARE @RequestsSection int = (SELECT TOP 1 Id FROM dbo.PageSection WHERE FeaturePageId = @RequestsPage AND PageTitle = 'Requests' AND IsDeleted = 0 ORDER BY Id);
IF @RequestsSection IS NULL THROW 50004, 'Section Requests of promote/requests not found', 1;
DECLARE @ApprovalsSection int = (SELECT TOP 1 s.Id FROM dbo.PageSection s JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId
                                 WHERE f.ProductId = @ProductId AND p.Slug = 'admin/approvals' AND s.PageTitle = 'Pending approvals' AND s.IsDeleted = 0 AND p.IsDeleted = 0 ORDER BY s.Id);
IF @ApprovalsSection IS NULL THROW 50005, 'Section Pending approvals of admin/approvals not found', 1;
DECLARE @ApartmentRole int = (SELECT Id FROM dbo.ProductRole WHERE ProductId = @ProductId AND RoleKey = 'ApartmentPartner' AND IsDeleted = 0);
IF @ApartmentRole IS NULL THROW 50006, 'Role ApartmentPartner not found', 1;

DECLARE @StatusOptions nvarchar(max) = N'[{"Text":"Open","Value":"Open","Style":"info"},{"Text":"Closed","Value":"Closed","Style":"neutral"}]';
DECLARE @DecisionOptions nvarchar(max) = N'[{"Text":"Accepted","Value":"Accepted","Style":"success"},{"Text":"Negotiating","Value":"Negotiating","Style":"warning"},{"Text":"Rejected","Value":"Rejected","Style":"danger"},{"Text":"Comment","Value":"Comment","Style":"neutral"}]';

BEGIN TRAN;

/* ---------- 1. Admin: approve brands ---------- */
DECLARE @ApprovalsFlow nvarchar(max) = N'{"events":{"OnLoad":[{"action":"callApi","url":"/api/product/brand/pending","httpMethod":"GET","bindAs":"list"}]},'
  + N'"rowActions":[{"key":"approve","label":"Approve","style":"success","httpMethod":"POST","url":"/api/product/brand/{{Row.id}}/approve"},'
  + N'{"key":"reject","label":"Reject","style":"danger","httpMethod":"POST","url":"/api/product/brand/{{Row.id}}/reject","confirm":"Reject this brand?"}],'
  + N'"list":{"search":true,"emptyText":"No brands waiting for approval"}}';
IF ISJSON(@ApprovalsFlow) <> 1 THROW 50010, 'Approvals workflow JSON is not valid', 1;
UPDATE dbo.PageSection SET WorkflowJson = @ApprovalsFlow, LayoutTemplate = 8, ModifiedAt = @Now
WHERE Id = @ApprovalsSection AND (ISNULL(WorkflowJson, N'') <> @ApprovalsFlow OR ISNULL(LayoutTemplate, 0) <> 8);
INSERT dbo.PageField (PageSectionId, FieldName, FieldType, EntityFieldName, DisplayOrder, IsRequired, IsVisible, IsReadOnly, Row, Width, IsActive, IsDeleted, CreatedAt)
SELECT @ApprovalsSection, v.FieldName, 2, v.Prop, v.Ord, 0, 1, 1, v.Ord, 12, 1, 0, @Now
FROM (VALUES ('Contact','ContactName',4), ('Phone','Phone',5)) v(FieldName, Prop, Ord)
WHERE NOT EXISTS (SELECT 1 FROM dbo.PageField x WHERE x.PageSectionId = @ApprovalsSection AND x.EntityFieldName = v.Prop AND x.IsDeleted = 0);

/* ---------- 2. Promote Brand: the choice page ---------- */
IF NOT EXISTS (SELECT 1 FROM dbo.FeaturePage WHERE ProductFeatureId = @FeatureId AND Slug = 'promote/choose' AND IsDeleted = 0)
  INSERT dbo.FeaturePage (ProductFeatureId, Slug, PageTitle, Description, EntityName, DisplayOrder, IsVisible, IsPublic, ShowInMenu,
                          RequiresApproval, IsEditableInStage, IsActive, IsDeleted, CreatedAt)
  VALUES (@FeatureId, 'promote/choose', 'Promote Brand', 'Book an event, or post a promotion request', 'PromotionPost', 5, 1, 0, 0, 0, 0, 1, 0, @Now);
DECLARE @ChoosePage int = (SELECT Id FROM dbo.FeaturePage WHERE ProductFeatureId = @FeatureId AND Slug = 'promote/choose' AND IsDeleted = 0);
IF NOT EXISTS (SELECT 1 FROM dbo.PageSection WHERE FeaturePageId = @ChoosePage AND PageTitle = 'Choose' AND IsDeleted = 0)
  INSERT dbo.PageSection (FeaturePageId, PageTitle, EntityName, DisplayOrder, LayoutTemplate, IsVisible, IsPublic, IsActive, IsDeleted, CreatedAt)
  VALUES (@ChoosePage, 'Choose', 'PromotionPost', 1, 7, 1, 0, 1, 0, @Now);
DECLARE @ChooseSection int = (SELECT TOP 1 Id FROM dbo.PageSection WHERE FeaturePageId = @ChoosePage AND PageTitle = 'Choose' AND IsDeleted = 0 ORDER BY Id);
/* Tiles: FieldType 60 (Button), Value = the route, Placeholder = the icon, Tooltip = the line under the title. */
INSERT dbo.PageField (PageSectionId, FieldName, FieldType, EntityFieldName, Value, Placeholder, Tooltip, DisplayOrder, IsRequired, IsVisible, IsReadOnly, Row, Width, IsActive, IsDeleted, CreatedAt)
SELECT @ChooseSection, t.Name, 60, t.Prop, t.Route, t.Icon, t.Note, t.Ord, 0, 1, 1, t.Ord, 12, 1, 0, @Now
FROM (VALUES ('Book Event','BookEvent','promote','fas fa-calendar-check','Search apartments & book events',1),
             ('Post Promotion Request','PostRequest','promote/post','fas fa-bullhorn','Let apartments reach out to you',2)) t(Name, Prop, Route, Icon, Note, Ord)
WHERE NOT EXISTS (SELECT 1 FROM dbo.PageField x WHERE x.PageSectionId = @ChooseSection AND x.EntityFieldName = t.Prop AND x.IsDeleted = 0);

/* ---------- 3. Promotion Requests ---------- */
DECLARE @RequestsFlow nvarchar(max) = N'{"events":{"OnLoad":[{"action":"callApi","url":"/api/product/promotionpost/requests","httpMethod":"GET","bindAs":"list"}],'
  + N'"OnRowClick":[{"action":"navigate","route":"promote/requests/{{Row.id}}"}]},"list":{"search":true,"emptyText":"No promotion requests yet"}}';
IF ISJSON(@RequestsFlow) <> 1 THROW 50011, 'Requests workflow JSON is not valid', 1;
UPDATE dbo.PageSection SET WorkflowJson = @RequestsFlow, LayoutTemplate = 8, ModifiedAt = @Now
WHERE Id = @RequestsSection AND (ISNULL(WorkflowJson, N'') <> @RequestsFlow OR ISNULL(LayoutTemplate, 0) <> 8);
/* The list shows the text budget the API builds instead of the BudgetMax number. */
UPDATE dbo.PageField SET IsDeleted = 1, ModifiedAt = @Now WHERE PageSectionId = @RequestsSection AND EntityFieldName = 'BudgetMax' AND IsDeleted = 0;
INSERT dbo.PageField (PageSectionId, FieldName, FieldType, EntityFieldName, DisplayOrder, IsRequired, IsVisible, IsReadOnly, Row, Width, IsActive, IsDeleted, CreatedAt)
SELECT @RequestsSection, v.FieldName, 2, v.Prop, v.Ord, 0, 1, 1, v.Ord, 12, 1, 0, @Now
FROM (VALUES ('Brand','BrandName',2), ('Budget','Budget',4), ('Your answer','MyDecision',6)) v(FieldName, Prop, Ord)
WHERE NOT EXISTS (SELECT 1 FROM dbo.PageField x WHERE x.PageSectionId = @RequestsSection AND x.EntityFieldName = v.Prop AND x.IsDeleted = 0);
UPDATE dbo.PageField SET DisplayOrder = o.N, Row = o.N, ModifiedAt = @Now
FROM dbo.PageField f JOIN (VALUES ('Title',1), ('BrandName',2), ('TargetLocation',3), ('Budget',4), ('Status',5), ('MyDecision',6)) o(E, N) ON o.E = f.EntityFieldName
WHERE f.PageSectionId = @RequestsSection AND f.IsDeleted = 0 AND (f.DisplayOrder <> o.N OR ISNULL(f.Row, 0) <> o.N);
UPDATE dbo.PageField SET OptionsJson = @StatusOptions, ModifiedAt = @Now WHERE PageSectionId = @RequestsSection AND EntityFieldName = 'Status' AND IsDeleted = 0 AND ISNULL(OptionsJson, N'') <> @StatusOptions;
UPDATE dbo.PageField SET OptionsJson = @DecisionOptions, ModifiedAt = @Now WHERE PageSectionId = @RequestsSection AND EntityFieldName = 'MyDecision' AND IsDeleted = 0 AND ISNULL(OptionsJson, N'') <> @DecisionOptions;

/* ---------- 4. Campaign Details ---------- */
DECLARE @DetailSave nvarchar(max) = N'{"mode":"internal","url":"/api/product/promotionpost/{{Route.id}}/reply","method":"POST","httpMethod":"POST","payloadSource":"page","payloadMap":{"decision":"Decision","message":"Message","apartmentId":"ApartmentId"},"successMessage":"Reply sent"}';
DECLARE @DetailFlow nvarchar(max) = N'{"events":{"OnSave":[{"action":"validatePage"},{"action":"save"},{"action":"evaluateRouting"}]},"routeRules":[{"route":"promote/requests","replace":true}]}';
IF NOT EXISTS (SELECT 1 FROM dbo.FeaturePage WHERE ProductFeatureId = @FeatureId AND Slug = 'promote/requests/{id}' AND IsDeleted = 0)
  INSERT dbo.FeaturePage (ProductFeatureId, Slug, PageTitle, Description, EntityName, DisplayOrder, IsVisible, IsPublic, ShowInMenu,
                          RequiresApproval, IsEditableInStage, IsActive, IsDeleted, CreatedAt)
  VALUES (@FeatureId, 'promote/requests/{id}', 'Campaign Details', 'One promotion post, its replies and your answer', 'PromotionPost', 95, 1, 0, 0, 0, 0, 1, 0, @Now);
DECLARE @DetailPage int = (SELECT Id FROM dbo.FeaturePage WHERE ProductFeatureId = @FeatureId AND Slug = 'promote/requests/{id}' AND IsDeleted = 0);
UPDATE dbo.FeaturePage SET SaveConfigJson = @DetailSave, WorkflowJson = @DetailFlow, ModifiedAt = @Now
WHERE Id = @DetailPage AND (ISNULL(SaveConfigJson, N'') <> @DetailSave OR ISNULL(WorkflowJson, N'') <> @DetailFlow);

IF NOT EXISTS (SELECT 1 FROM dbo.PageSection WHERE FeaturePageId = @DetailPage AND PageTitle = 'Campaign' AND IsDeleted = 0)
  INSERT dbo.PageSection (FeaturePageId, PageTitle, EntityName, DisplayOrder, IsVisible, IsPublic, IsActive, IsDeleted, CreatedAt, WorkflowJson)
  VALUES (@DetailPage, 'Campaign', 'PromotionPost', 1, 1, 0, 1, 0, @Now,
          N'{"events":{"OnLoad":[{"action":"callApi","url":"/api/product/promotionpost/{{Route.id}}/details","httpMethod":"GET","bindAs":"object"}]}}');
IF NOT EXISTS (SELECT 1 FROM dbo.PageSection WHERE FeaturePageId = @DetailPage AND PageTitle = 'Replies' AND IsDeleted = 0)
  INSERT dbo.PageSection (FeaturePageId, PageTitle, EntityName, DisplayOrder, LayoutTemplate, IsVisible, IsPublic, IsActive, IsDeleted, CreatedAt, WorkflowJson)
  VALUES (@DetailPage, 'Replies', 'PromotionReply', 2, 8, 1, 0, 1, 0, @Now,
          N'{"events":{"OnLoad":[{"action":"callApi","url":"/api/product/promotionpost/{{Route.id}}/replies","httpMethod":"GET","bindAs":"list"}]},"list":{"search":false,"refresh":false,"emptyText":"No replies yet"}}');
IF NOT EXISTS (SELECT 1 FROM dbo.PageSection WHERE FeaturePageId = @DetailPage AND PageTitle = 'Your reply' AND IsDeleted = 0)
  INSERT dbo.PageSection (FeaturePageId, PageTitle, EntityName, DisplayOrder, IsVisible, IsPublic, IsActive, IsDeleted, CreatedAt)
  VALUES (@DetailPage, 'Your reply', 'PromotionReply', 3, 1, 0, 1, 0, @Now);
DECLARE @CampaignSection int = (SELECT TOP 1 Id FROM dbo.PageSection WHERE FeaturePageId = @DetailPage AND PageTitle = 'Campaign' AND IsDeleted = 0 ORDER BY Id);
DECLARE @RepliesSection int  = (SELECT TOP 1 Id FROM dbo.PageSection WHERE FeaturePageId = @DetailPage AND PageTitle = 'Replies' AND IsDeleted = 0 ORDER BY Id);
DECLARE @ReplySection int    = (SELECT TOP 1 Id FROM dbo.PageSection WHERE FeaturePageId = @DetailPage AND PageTitle = 'Your reply' AND IsDeleted = 0 ORDER BY Id);

/* Read-only labels named like the CampaignDetails / PromotionReplyItem properties. FieldType 2 = Label, 7 = Date. */
INSERT dbo.PageField (PageSectionId, FieldName, FieldType, EntityFieldName, OptionsJson, DisplayOrder, IsRequired, IsVisible, IsReadOnly, Row, Width, IsActive, IsDeleted, CreatedAt)
SELECT s.Sec, s.FieldName, s.FieldType, s.Prop, s.Options, s.Ord, 0, 1, 1, s.Ord, 12, 1, 0, @Now
FROM (VALUES
  (@CampaignSection, 'Campaign',    2, 'Title',           CAST(NULL AS nvarchar(max)), 1),
  (@CampaignSection, 'Brand',       2, 'BrandName',       NULL, 2),
  (@CampaignSection, 'Location',    2, 'TargetLocation',  NULL, 3),
  (@CampaignSection, 'From',        7, 'StartDate',       NULL, 4),
  (@CampaignSection, 'To',          7, 'EndDate',         NULL, 5),
  (@CampaignSection, 'Budget',      2, 'Budget',          NULL, 6),
  (@CampaignSection, 'Venues',      2, 'VenueTypes',      NULL, 7),
  (@CampaignSection, 'Description', 2, 'Description',     NULL, 8),
  (@CampaignSection, 'Offer',       2, 'OfferToApartment',NULL, 9),
  (@CampaignSection, 'Status',      2, 'Status',          @StatusOptions, 10),
  (@CampaignSection, 'Your answer', 2, 'MyDecision',      @DecisionOptions, 11),
  (@CampaignSection, 'Your access', 2, 'Access',          NULL, 12),
  (@RepliesSection,  'Apartment',   2, 'ApartmentName',   NULL, 1),
  (@RepliesSection,  'From',        2, 'AuthorRole',      NULL, 2),
  (@RepliesSection,  'Reply',       2, 'Decision',        @DecisionOptions, 3),
  (@RepliesSection,  'Message',     2, 'Message',         NULL, 4)) s(Sec, FieldName, FieldType, Prop, Options, Ord)
WHERE NOT EXISTS (SELECT 1 FROM dbo.PageField x WHERE x.PageSectionId = s.Sec AND x.EntityFieldName = s.Prop AND x.IsDeleted = 0);

/* The reply form. Access (from the API) decides what shows:
   "Can reply"   (apartment partner, post open): the apartment (a drop-down of their own), a message, and Accept / Negotiate / Reject
                 as three buttons (CssClass "higgs-actions": each option is a button that picks it and saves).
   "Can comment" (the brand that owns the post, an apartment has replied): the apartment that replied, a message and the Save button;
                 no decision is sent, which the API reads as a comment.
   "View only"   (Admin, others): nothing, so there is no button either.
   FieldType 20 = DropDown (choices from the lookup), 22 = RadioButton, 3 = TextArea. */
DECLARE @CondAny nvarchar(max) = N'{{Fields.Access}} != ''View only''';
DECLARE @CondReply nvarchar(max) = N'{{Fields.Access}} == ''Can reply''';
DECLARE @Actions nvarchar(max) = N'["Accept","Negotiate","Reject"]';
IF NOT EXISTS (SELECT 1 FROM dbo.PageField WHERE PageSectionId = @ReplySection AND EntityFieldName = 'ApartmentId' AND IsDeleted = 0)
  INSERT dbo.PageField (PageSectionId, FieldName, FieldType, EntityFieldName, OptionsJson, RenderConditionExpression, DisplayOrder, IsRequired, IsVisible, IsReadOnly, Row, Width, IsActive, IsDeleted, CreatedAt)
  VALUES (@ReplySection, 'Apartment', 20, 'ApartmentId', N'{"lookup":"promotion-apartments"}', @CondAny, 1, 0, 1, 0, 1, 12, 1, 0, @Now);
IF NOT EXISTS (SELECT 1 FROM dbo.PageField WHERE PageSectionId = @ReplySection AND EntityFieldName = 'Message' AND IsDeleted = 0)
  INSERT dbo.PageField (PageSectionId, FieldName, FieldType, EntityFieldName, Placeholder, RenderConditionExpression, ValidationRulesJson, DisplayOrder, IsRequired, IsVisible, IsReadOnly, Row, Width, IsActive, IsDeleted, CreatedAt)
  VALUES (@ReplySection, 'Message', 3, 'Message', N'Say what you would like to change (needed for Negotiate)', @CondAny, N'{"maxLength":1000}', 2, 0, 1, 0, 2, 12, 1, 0, @Now);
IF NOT EXISTS (SELECT 1 FROM dbo.PageField WHERE PageSectionId = @ReplySection AND EntityFieldName = 'Decision' AND IsDeleted = 0)
  INSERT dbo.PageField (PageSectionId, FieldName, FieldType, EntityFieldName, OptionsJson, CssClass, RenderConditionExpression, DisplayOrder, IsRequired, IsVisible, IsReadOnly, Row, Width, IsActive, IsDeleted, CreatedAt)
  VALUES (@ReplySection, 'Your answer', 22, 'Decision', @Actions, N'higgs-actions', @CondReply, 3, 1, 1, 0, 3, 12, 1, 0, @Now);
/* Runs after an earlier version of this script (chips): bring the fields to the current design. */
UPDATE dbo.PageField SET OptionsJson = @Actions, CssClass = N'higgs-actions', RenderConditionExpression = @CondReply, DisplayOrder = 3, Row = 3, ModifiedAt = @Now
WHERE PageSectionId = @ReplySection AND EntityFieldName = 'Decision' AND IsDeleted = 0
  AND (ISNULL(CssClass, N'') <> N'higgs-actions' OR ISNULL(RenderConditionExpression, N'') <> @CondReply OR ISNULL(OptionsJson, N'') <> @Actions);
UPDATE dbo.PageField SET RenderConditionExpression = @CondAny, ModifiedAt = @Now
WHERE PageSectionId = @ReplySection AND EntityFieldName = 'Message' AND IsDeleted = 0 AND ISNULL(RenderConditionExpression, N'') <> @CondAny;

/* ---------- Access ---------- */
/* Apartment Partner: the two request pages only (edit on the detail page, which is where the reply is sent), unless it already holds the feature. */
INSERT dbo.ProductRoleAccess (ProductRoleId, ProductFeatureId, FeaturePageId, CanEdit, CreatedAt)
SELECT @ApartmentRole, @FeatureId, p.Id, p.Edit, @Now
FROM (VALUES (@RequestsPage, 0), (@DetailPage, 1)) p(Id, Edit)
WHERE NOT EXISTS (SELECT 1 FROM dbo.ProductRoleAccess a WHERE a.ProductRoleId = @ApartmentRole AND a.ProductFeatureId = @FeatureId AND (a.FeaturePageId IS NULL OR a.FeaturePageId = 0 OR a.FeaturePageId = p.Id));
/* Admin and Brand Partner already hold the whole feature (Admin to view, Brand Partner to edit). */

/* ---------- Menus ---------- */
/* Brand Partner: "Promote" opens the choice page. */
UPDATE dbo.ProductNavigation SET Route = 'promote/choose', FeaturePageId = @ChoosePage, ModifiedAt = @Now
WHERE ProductId = @ProductId AND Route = 'promote' AND NavigationType = 2 AND IsDeleted = 0;
/* Apartment Partner: a "Requests" item next to Home, if the category exists. */
INSERT dbo.ProductNavigation (ProductId, Platform, ParentId, NavigationType, NavigationGroup, Name, Icon, Route, DisplayOrder, IsVisible, IsActive,
                              ProductFeatureId, FeaturePageId, IsDeleted, CreatedAt)
SELECT @ProductId, c.Platform, c.Id, 2, c.NavigationGroup, 'Requests', 'bullhorn', 'promote/requests', 8, 1, 1, @FeatureId, @RequestsPage, 0, @Now
FROM dbo.ProductNavigation c
WHERE c.ProductId = @ProductId AND c.Name = 'Apartment Partner' AND c.NavigationType = 1 AND c.IsDeleted = 0
  AND NOT EXISTS (SELECT 1 FROM dbo.ProductNavigation x WHERE x.ProductId = @ProductId AND x.ParentId = c.Id AND x.Route = 'promote/requests' AND x.IsDeleted = 0);

COMMIT;

SELECT pg.Slug, pg.PageTitle, (SELECT COUNT(*) FROM dbo.PageSection s WHERE s.FeaturePageId = pg.Id AND s.IsDeleted = 0) AS Sections
FROM dbo.FeaturePage pg WHERE pg.Id IN (@ChoosePage, @RequestsPage, @DetailPage);

/* ---------- Undo (run by hand) ----------
BEGIN TRAN;
DECLARE @F int = (SELECT f.Id FROM dbo.ProductFeature f JOIN dbo.Product pr ON pr.Id = f.ProductId WHERE pr.Code = 'KONNET' AND f.FeatureCode = 'brand-promotion' AND f.IsDeleted = 0);
DECLARE @P TABLE (Id int);
INSERT @P SELECT Id FROM dbo.FeaturePage WHERE ProductFeatureId = @F AND Slug IN ('promote/choose','promote/requests/{id}') AND IsDeleted = 0;
UPDATE dbo.ProductNavigation SET Route = 'promote', FeaturePageId = (SELECT Id FROM dbo.FeaturePage WHERE ProductFeatureId = @F AND Slug = 'promote' AND IsDeleted = 0) WHERE Route = 'promote/choose';
UPDATE dbo.ProductNavigation SET IsDeleted = 1 WHERE Route = 'promote/requests' AND NavigationType = 2;
DELETE dbo.ProductRoleAccess WHERE FeaturePageId IN (SELECT Id FROM @P) OR (FeaturePageId = (SELECT Id FROM dbo.FeaturePage WHERE ProductFeatureId = @F AND Slug = 'promote/requests' AND IsDeleted = 0) AND ProductRoleId = (SELECT r.Id FROM dbo.ProductRole r JOIN dbo.Product pr ON pr.Id = r.ProductId WHERE pr.Code = 'KONNET' AND r.RoleKey = 'ApartmentPartner' AND r.IsDeleted = 0));
UPDATE dbo.PageField SET IsDeleted = 1 WHERE PageSectionId IN (SELECT Id FROM dbo.PageSection WHERE FeaturePageId IN (SELECT Id FROM @P));
UPDATE dbo.PageSection SET IsDeleted = 1 WHERE FeaturePageId IN (SELECT Id FROM @P);
UPDATE dbo.FeaturePage SET IsDeleted = 1 WHERE Id IN (SELECT Id FROM @P);
-- Promotion Requests goes back to the GetAll list, as docs/konnet-list-fixes-and-cards.sql set it up.
UPDATE s SET s.WorkflowJson = N'{"events":{"OnLoad":[{"action":"callApi","url":"/api/product/promotionpost/GetAll","httpMethod":"GET","bindAs":"list"}]},"list":{"search":true}}'
FROM dbo.PageSection s JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId WHERE p.ProductFeatureId = @F AND p.Slug = 'promote/requests' AND s.PageTitle = 'Requests';
UPDATE f SET f.IsDeleted = 0 FROM dbo.PageField f JOIN dbo.PageSection s ON s.Id = f.PageSectionId JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId
WHERE p.ProductFeatureId = @F AND p.Slug = 'promote/requests' AND s.PageTitle = 'Requests' AND f.EntityFieldName = 'BudgetMax';
UPDATE f SET f.IsDeleted = 1 FROM dbo.PageField f JOIN dbo.PageSection s ON s.Id = f.PageSectionId JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId
WHERE p.ProductFeatureId = @F AND p.Slug = 'promote/requests' AND s.PageTitle = 'Requests' AND f.EntityFieldName IN ('BrandName','Budget','MyDecision');
-- Admin approvals: back to an empty list.
UPDATE s SET s.WorkflowJson = NULL FROM dbo.PageSection s JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId JOIN dbo.Product pr ON pr.Id = f.ProductId
WHERE pr.Code = 'KONNET' AND p.Slug = 'admin/approvals' AND s.PageTitle = 'Pending approvals';
UPDATE f SET f.IsDeleted = 1 FROM dbo.PageField f JOIN dbo.PageSection s ON s.Id = f.PageSectionId JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId JOIN dbo.ProductFeature pf ON pf.Id = p.ProductFeatureId JOIN dbo.Product pr ON pr.Id = pf.ProductId
WHERE pr.Code = 'KONNET' AND p.Slug = 'admin/approvals' AND s.PageTitle = 'Pending approvals' AND f.EntityFieldName IN ('ContactName','Phone');
COMMIT;
*/

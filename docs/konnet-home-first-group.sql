/* Konnet draft metadata (PlatformDB): Home screens, first group. Data only, draft rows only (nothing is published), idempotent,
   one transaction. NOT run on any database yet (needs a SQL Server; no schema change). Run with sqlcmd -I -f 65001 AFTER the Product API of this
   change is deployed, then publish Konnet. Undo: the block at the end.

   Everything is metadata: sections, their order, their data URL and their buttons. No Konnet code in dowhatta.web: it uses the
   section types, list rules (OnRowClick, rowActions with hideWhen) and render conditions that every product already has.

   1. Summary on top, on all four homes (a section keeps its place by DisplayOrder; the new ones use -100.. so they sit above the rest):
        All four        the greeting ("Hi, name", "Welcome back, Admin"), when the home has one, stays first, above the summary
        Admin           Welcome, Partners (the visible tiles), then Needs your attention
        Field Partner   Summary (new tiles: tasks today, done today, apartments added), then Notice, then Today's progress
        Apartment       Summary, Upcoming amount, then Booking requests
        Brand           Summary, Upcoming amount (already first), then Notice
   2. Admin "Needs your attention" (new, Cards): one row per thing waiting, from GET konnet/home/admin -> attention
      [{key,title,count,severity,route}]. A row opens its page (OnRowClick navigate {{Row.route}}). Empty list says "Nothing needs your attention".
   3. Apartment Partner "Booking requests" (new, Cards): the Pending requests from GET konnet/home/apartment-partner -> requests, with Confirm
      and Decline (the same endpoints and rowActions as the Bookings list). The buttons draw only for a role that can edit the page, so the
      Apartment Partner role gets CanEdit on home/apartment-partner.
   4. "Notice" (new, one Label, shown only while the API sends text): Field Partner ("Your profile is waiting for approval...") and Brand Partner
      ("Your brand is waiting for approval..."). The label's RenderConditionExpression is "Fields.Notice", as the Add Apartment profile notice.
      It is a Plain section with an EMPTY title and an empty field name, so an approved partner sees nothing (no empty card) and an unapproved one sees
      the message once (checked by rendering the page). Such a section is found by its empty title. A first version of this script called it "Notice"
      as a titled card; this run renames that one in place.
   5. Attention rows open: overdue tasks -> admin/tasks, partner approvals -> field-partners, brand approvals -> admin/approvals (brands), apartment changes
      -> admin/apartments, stale bookings -> admin/bookings (set in the API).
   Field types (PageFieldType): 2 Label, 60 Button (tile). Section layoutTemplate: 7 Tiles, 8 Cards. */
SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;

DECLARE @ProductId int = (SELECT Id FROM dbo.Product WHERE Code = 'KONNET' AND IsDeleted = 0);
IF @ProductId IS NULL THROW 50001, 'No live product with code KONNET', 1;
DECLARE @Now datetimeoffset = SYSDATETIMEOFFSET();
DECLARE @ApartmentRole int = (SELECT Id FROM dbo.ProductRole WHERE ProductId = @ProductId AND RoleKey = 'ApartmentPartner' AND IsDeleted = 0);
IF @ApartmentRole IS NULL THROW 50002, 'Role ApartmentPartner not found', 1;

DECLARE @pages TABLE (Slug nvarchar(256), Id int);
INSERT @pages SELECT p.Slug, p.Id FROM dbo.FeaturePage p JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId
 WHERE f.ProductId = @ProductId AND f.IsDeleted = 0 AND p.IsDeleted = 0 AND p.Slug IN ('admin/dashboard', 'home/field-partner', 'home/apartment-partner', 'brand/dashboard');
IF (SELECT COUNT(*) FROM @pages) <> 4 THROW 50003, 'One of the four home pages is missing; nothing changed', 1;
DECLARE @Admin int = (SELECT Id FROM @pages WHERE Slug = 'admin/dashboard'), @Fp int = (SELECT Id FROM @pages WHERE Slug = 'home/field-partner'),
        @Apt int = (SELECT Id FROM @pages WHERE Slug = 'home/apartment-partner'), @Brand int = (SELECT Id FROM @pages WHERE Slug = 'brand/dashboard');

DECLARE @AdminUrl nvarchar(100) = N'/api/product/konnet/home/admin', @FpUrl nvarchar(100) = N'/api/product/konnet/home/field-partner',
        @AptUrl nvarchar(100) = N'/api/product/konnet/home/apartment-partner', @BrandUrl nvarchar(100) = N'/api/product/konnet/home/brand-partner';
DECLARE @Severity nvarchar(max) = N'[{"Text":"Urgent","Value":"danger","Style":"danger"},{"Text":"Needs attention","Value":"warning","Style":"warning"}]';
DECLARE @Actions nvarchar(max) = N'['
  + N'{"key":"confirm","label":"Confirm","style":"success","httpMethod":"POST","url":"/api/product/booking/{{Row.id}}/confirm","confirm":"Confirm this booking?","hideWhen":{"canConfirm":"false"}},'
  + N'{"key":"decline","label":"Decline","style":"danger","httpMethod":"POST","url":"/api/product/booking/{{Row.id}}/decline","confirm":"Decline this booking? The brand will see it as cancelled.","hideWhen":{"canDecline":"false"}}]';

BEGIN TRAN;

/* ---- A first version of this script made "Notice" a titled card; make it the untitled Plain section (a rerun on a database that has it) ---- */
UPDATE dbo.PageSection SET PageTitle = N'', LayoutTemplate = 2, ModifiedAt = @Now
WHERE FeaturePageId IN (@Fp, @Brand) AND PageTitle = N'Notice' AND IsDeleted = 0;
UPDATE f SET f.FieldName = N'', f.ModifiedAt = @Now FROM dbo.PageField f JOIN dbo.PageSection s ON s.Id = f.PageSectionId
WHERE s.FeaturePageId IN (@Fp, @Brand) AND s.PageTitle = N'' AND f.EntityFieldName = N'Notice' AND f.IsDeleted = 0 AND f.FieldName <> N'';

/* ---- New sections (a section is found by page and title, so a second run adds nothing) ---- */
DECLARE @new TABLE (PageId int, Title nvarchar(100), Entity nvarchar(100), Ord int, Layout int NULL, Flow nvarchar(max));
INSERT @new VALUES
 (@Admin, N'Needs your attention', N'PartnerTask', -99, 8,
   N'{"events":{"OnLoad":[{"action":"callApi","url":"' + @AdminUrl + N'","httpMethod":"GET","resultPath":"attention","bindAs":"list"}],"OnRowClick":[{"action":"navigate","route":"{{Row.route}}"}]},"list":{"refresh":false,"emptyText":"Nothing needs your attention"},"section":{"cssClass":"konnet-admin"}}'),
 (@Fp, N'Summary', N'PartnerTask', -100, 7,
   N'{"events":{"OnLoad":[{"action":"callApi","url":"' + @FpUrl + N'","httpMethod":"GET","bindAs":"object"}]},"section":{"cssClass":"konnet-admin konnet-stat-tiles"}}'),
 (@Fp, N'', N'PartnerTask', -99, 2,
   N'{"events":{"OnLoad":[{"action":"callApi","url":"' + @FpUrl + N'","httpMethod":"GET","bindAs":"object"}]},"section":{"cssClass":"konnet-admin"}}'),
 (@Apt, N'Booking requests', N'Booking', -98, 8,
   N'{"events":{"OnLoad":[{"action":"callApi","url":"' + @AptUrl + N'","httpMethod":"GET","resultPath":"requests","bindAs":"list"}]},"rowActions":' + @Actions + N',"list":{"refresh":false,"emptyText":"No requests waiting for you"},"section":{"cssClass":"konnet-admin"}}'),
 (@Brand, N'', N'Booking', -97, 2,
   N'{"events":{"OnLoad":[{"action":"callApi","url":"' + @BrandUrl + N'","httpMethod":"GET","bindAs":"object"}]},"section":{"cssClass":"konnet-admin"}}');
INSERT dbo.PageSection (FeaturePageId, PageTitle, EntityName, DisplayOrder, IsVisible, LayoutTemplate, WorkflowJson, IsPublic, IsActive, CreatedAt, IsDeleted)
SELECT n.PageId, n.Title, n.Entity, n.Ord, 1, n.Layout, n.Flow, 0, 1, @Now, 0 FROM @new n
WHERE NOT EXISTS (SELECT 1 FROM dbo.PageSection x WHERE x.FeaturePageId = n.PageId AND x.PageTitle = n.Title AND x.IsDeleted = 0);

DECLARE @Attention int = (SELECT TOP 1 Id FROM dbo.PageSection WHERE FeaturePageId = @Admin AND PageTitle = N'Needs your attention' AND IsDeleted = 0 ORDER BY Id),
        @FpSummary int = (SELECT TOP 1 Id FROM dbo.PageSection WHERE FeaturePageId = @Fp AND PageTitle = N'Summary' AND IsDeleted = 0 ORDER BY Id),
        @FpNotice int = (SELECT TOP 1 Id FROM dbo.PageSection WHERE FeaturePageId = @Fp AND PageTitle = N'' AND IsDeleted = 0 ORDER BY Id),
        @Requests int = (SELECT TOP 1 Id FROM dbo.PageSection WHERE FeaturePageId = @Apt AND PageTitle = N'Booking requests' AND IsDeleted = 0 ORDER BY Id),
        @AptBookings int = (SELECT TOP 1 Id FROM dbo.PageSection WHERE FeaturePageId = @Apt AND PageTitle = N'Upcoming bookings' AND IsDeleted = 0 ORDER BY Id),
        @BrandNotice int = (SELECT TOP 1 Id FROM dbo.PageSection WHERE FeaturePageId = @Brand AND PageTitle = N'' AND IsDeleted = 0 ORDER BY Id);
IF @AptBookings IS NULL THROW 50004, 'Section "Upcoming bookings" of home/apartment-partner is missing; nothing changed', 1;

/* ---- Fields of the new sections ---- */
-- Needs your attention: title, count and a badge (Urgent / Needs attention); the row opens the page in "route" (not drawn).
INSERT dbo.PageField (PageSectionId, FieldName, FieldType, EntityFieldName, OptionsJson, DisplayOrder, IsRequired, IsVisible, IsReadOnly, Row, Width, IsActive, IsDeleted, CreatedAt)
SELECT @Attention, f.FieldName, 2, f.E, f.Opt, f.N, 0, 1, 1, f.N, 12, 1, 0, @Now
FROM (VALUES (N'Title', N'Title', CAST(NULL AS nvarchar(max)), 1), (N'Severity', N'Severity', @Severity, 2)) f(FieldName, E, Opt, N)
WHERE NOT EXISTS (SELECT 1 FROM dbo.PageField x WHERE x.PageSectionId = @Attention AND x.EntityFieldName = f.E AND x.IsDeleted = 0);

-- Field Partner Summary tiles: label, route (Value), icon (Placeholder), count as the note (Tooltip).
INSERT dbo.PageField (PageSectionId, FieldName, FieldType, EntityFieldName, Value, Placeholder, Tooltip, DisplayOrder, IsRequired, IsVisible, IsReadOnly, Row, Width, IsActive, IsDeleted, CreatedAt)
SELECT @FpSummary, t.Label, 60, t.E, t.Route, t.Icon, t.Note, t.N, 0, 1, 1, t.Row, 6, 1, 0, @Now
FROM (VALUES (N'TasksToday',   N'Tasks today',    N'tasks',      N'fas fa-clipboard-list', N'{todayProgress.total}',     1, 1),
             (N'DoneToday',    N'Done today',     N'tasks',      N'fas fa-check-circle',   N'{todayProgress.completed}', 2, 1),
             (N'ApartmentsAdded', N'My apartments', N'apartments', N'fas fa-building',      N'{apartmentsAdded}',         3, 2)) t(E, Label, Route, Icon, Note, N, Row)
WHERE NOT EXISTS (SELECT 1 FROM dbo.PageField x WHERE x.PageSectionId = @FpSummary AND x.EntityFieldName = t.E AND x.IsDeleted = 0);

-- Notices: one Label each, drawn only while the API sent text (Fields.Notice).
INSERT dbo.PageField (PageSectionId, FieldName, FieldType, EntityFieldName, DisplayOrder, IsRequired, IsVisible, IsReadOnly, Row, Width, IsActive, IsDeleted, RenderConditionExpression, CreatedAt)
SELECT s.Id, N'', 2, N'Notice', 1, 0, 1, 1, 1, 12, 1, 0, N'Fields.Notice', @Now
FROM (VALUES (@FpNotice), (@BrandNotice)) s(Id)
WHERE s.Id IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.PageField x WHERE x.PageSectionId = s.Id AND x.EntityFieldName = N'Notice' AND x.IsDeleted = 0);

-- Booking requests: the same fields, order and status badges as "Upcoming bookings" (copied, so they stay alike).
INSERT dbo.PageField (PageSectionId, FieldName, FieldType, EntityFieldName, OptionsJson, DisplayOrder, IsRequired, IsVisible, IsReadOnly, Row, Width, IsActive, IsDeleted, CreatedAt)
SELECT @Requests, f.FieldName, f.FieldType, f.EntityFieldName, f.OptionsJson, f.DisplayOrder, 0, f.IsVisible, 1, f.Row, f.Width, 1, 0, @Now
FROM dbo.PageField f
WHERE f.PageSectionId = @AptBookings AND f.IsDeleted = 0
  AND NOT EXISTS (SELECT 1 FROM dbo.PageField x WHERE x.PageSectionId = @Requests AND x.EntityFieldName = f.EntityFieldName AND x.IsDeleted = 0);

/* ---- Order: summary first on every home. Negative orders sit above whatever the page already has. ---- */
UPDATE s SET s.DisplayOrder = o.Ord, s.ModifiedAt = @Now
FROM dbo.PageSection s
JOIN (VALUES (@Admin, N'Partners', -100), (@Admin, N'Needs your attention', -99),
             (@Fp, N'Summary', -100), (@Fp, N'', -99), (@Fp, N'Today''s progress', -98),
             (@Apt, N'Summary', -100), (@Apt, N'Upcoming amount', -99), (@Apt, N'Booking requests', -98),
             (@Brand, N'Summary', -100), (@Brand, N'Upcoming amount', -99), (@Brand, N'', -98)) o(PageId, Title, Ord)
  ON s.FeaturePageId = o.PageId AND s.PageTitle = o.Title
WHERE s.IsDeleted = 0 AND s.DisplayOrder <> o.Ord;

/* ---- The greeting ("Hi, name" / "Welcome back, Admin", a Greeting-template section, drawn in place of the page title) stays the very first thing,
        above the summary: any visible Greeting section (template 5, or one titled Welcome) of the four homes goes to -101. The Field Partner greeting
        was at order 0 and ended up below Up next; Admin has "Welcome". The Apartment and Brand homes have no greeting today; if one is added it lands right. ---- */
UPDATE dbo.PageSection SET DisplayOrder = -101, ModifiedAt = @Now
WHERE FeaturePageId IN (@Admin, @Fp, @Apt, @Brand) AND IsDeleted = 0 AND IsVisible = 1 AND (LayoutTemplate = 5 OR PageTitle = N'Welcome') AND DisplayOrder <> -101;

/* ---- Edit right: Confirm / Decline draw only for a role that can edit the page ---- */
UPDATE dbo.ProductRoleAccess SET CanEdit = 1 WHERE ProductRoleId = @ApartmentRole AND FeaturePageId = @Apt AND CanEdit = 0;
INSERT dbo.ProductRoleAccess (ProductRoleId, ProductFeatureId, FeaturePageId, CanEdit, CreatedAt)
SELECT @ApartmentRole, p.ProductFeatureId, p.Id, 1, @Now FROM dbo.FeaturePage p
WHERE p.Id = @Apt AND NOT EXISTS (SELECT 1 FROM dbo.ProductRoleAccess x WHERE x.ProductRoleId = @ApartmentRole AND x.FeaturePageId = @Apt);

COMMIT;

SELECT p.Slug, s.DisplayOrder, s.PageTitle, s.LayoutTemplate, s.IsVisible, (SELECT COUNT(*) FROM dbo.PageField f WHERE f.PageSectionId = s.Id AND f.IsDeleted = 0) AS Fields
FROM dbo.PageSection s JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId
WHERE s.FeaturePageId IN (@Admin, @Fp, @Apt, @Brand) AND s.IsDeleted = 0 ORDER BY p.Slug, s.DisplayOrder, s.Id;

/* Undo (run by hand, then publish). Removes the five new sections with their fields. The old order is not restored: sections that existed keep
   their negative orders, which still lists them first (the Brand home and Admin tiles were already first). The greeting goes back to where it was: Field
   Partner 0, Admin -2 (the second block below; run it too). Note CanEdit on home/apartment-partner stays 1
   (harmless: the page has no other buttons); set it to 0 by hand if it was 0 before (look at the select you ran first).
BEGIN TRAN;
UPDATE f SET f.IsDeleted = 1, f.ModifiedAt = SYSDATETIMEOFFSET() FROM dbo.PageField f JOIN dbo.PageSection s ON s.Id = f.PageSectionId JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId
WHERE s.IsDeleted = 0 AND ((p.Slug = 'admin/dashboard' AND s.PageTitle = 'Needs your attention') OR (p.Slug = 'home/field-partner' AND s.PageTitle IN ('Summary', ''))
   OR (p.Slug = 'home/apartment-partner' AND s.PageTitle = 'Booking requests') OR (p.Slug = 'brand/dashboard' AND s.PageTitle = ''));
UPDATE s SET s.IsDeleted = 1, s.ModifiedAt = SYSDATETIMEOFFSET() FROM dbo.PageSection s JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId
WHERE s.IsDeleted = 0 AND ((p.Slug = 'admin/dashboard' AND s.PageTitle = 'Needs your attention') OR (p.Slug = 'home/field-partner' AND s.PageTitle IN ('Summary', ''))
   OR (p.Slug = 'home/apartment-partner' AND s.PageTitle = 'Booking requests') OR (p.Slug = 'brand/dashboard' AND s.PageTitle = ''));
UPDATE s SET s.DisplayOrder = CASE p.Slug WHEN 'admin/dashboard' THEN -2 ELSE 0 END, s.ModifiedAt = SYSDATETIMEOFFSET()
FROM dbo.PageSection s JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId
WHERE p.Slug IN ('admin/dashboard', 'home/field-partner') AND s.IsDeleted = 0 AND s.IsVisible = 1 AND (s.LayoutTemplate = 5 OR s.PageTitle = 'Welcome') AND s.DisplayOrder = -101;
COMMIT; */

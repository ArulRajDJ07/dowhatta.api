/* Konnet draft metadata (PlatformDB): the Admin screens as on the deck (slide 2 phone, slide 3 desktop).
   Uses only section types, list options and endpoints that already exist. Data only, nothing published,
   idempotent, one transaction. Undo at the end.
   - Admin Dashboard: "Welcome back, Admin" (Greeting 5), partner tiles with counts (Tiles 7), Approve Partners as
     before, today's progress across field partners (Highlight 6) and today's tasks as cards (the "Field partner
     activity" list, from the admin home's task locations). The old "Partner counts" block is hidden (the tiles show them).
   - New Admin pages: admin/tasks (every partner task, Today / Upcoming / Completed tabs, status badges) and
     admin/apartments (every apartment), both under the Admin Dashboard feature, so only Admin can open them.
   - Menus: on the phone an "Admin" group first (Dashboard, Field Partners, All Tasks, Apartments, Approvals), so the
     Admin's bottom bar starts with them; on the portal All Tasks and Apartments join the Admin group. */
SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;

DECLARE @ProductId int = (SELECT Id FROM dbo.Product WHERE Code = 'KONNET' AND IsDeleted = 0);
IF @ProductId IS NULL THROW 50001, 'No live product with code KONNET', 1;
DECLARE @Now datetimeoffset = SYSDATETIMEOFFSET();
DECLARE @AdminFeature int = (SELECT Id FROM dbo.ProductFeature WHERE ProductId = @ProductId AND FeatureCode = 'admin-dashboard' AND IsDeleted = 0);
DECLARE @Dashboard int = (SELECT p.Id FROM dbo.FeaturePage p WHERE p.ProductFeatureId = @AdminFeature AND p.Slug = 'admin/dashboard' AND p.IsDeleted = 0);
DECLARE @Approve int = (SELECT s.Id FROM dbo.PageSection s WHERE s.FeaturePageId = @Dashboard AND s.PageTitle = 'Approve Partners' AND s.IsDeleted = 0);
DECLARE @Counts int = (SELECT s.Id FROM dbo.PageSection s WHERE s.FeaturePageId = @Dashboard AND s.PageTitle = 'Partner counts' AND s.IsDeleted = 0);
DECLARE @Activity int = (SELECT s.Id FROM dbo.PageSection s WHERE s.FeaturePageId = @Dashboard AND s.WorkflowJson LIKE '%liveLocations%' AND s.IsDeleted = 0);
DECLARE @TaskStatus nvarchar(max) = (SELECT TOP 1 f.OptionsJson FROM dbo.PageField f JOIN dbo.PageSection s ON s.Id = f.PageSectionId JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId
                                     JOIN dbo.ProductFeature pf ON pf.Id = p.ProductFeatureId
                                     WHERE pf.ProductId = @ProductId AND p.Slug = 'tasks' AND f.EntityFieldName = 'Status' AND f.IsDeleted = 0 AND f.OptionsJson LIKE '%"Style"%');
IF @AdminFeature IS NULL OR @Dashboard IS NULL OR @Approve IS NULL OR @Counts IS NULL OR @Activity IS NULL OR @TaskStatus IS NULL
    THROW 50002, 'An admin dashboard part this script expects is missing', 1;
DECLARE @AdminHome nvarchar(200) = N'/api/product/konnet/home/admin';

BEGIN TRAN;

/* ---------- Admin Dashboard ---------- */
DECLARE @Welcome int = (SELECT Id FROM dbo.PageSection WHERE FeaturePageId = @Dashboard AND PageTitle = 'Welcome' AND IsDeleted = 0);
IF @Welcome IS NULL
BEGIN
    INSERT dbo.PageSection (FeaturePageId, PageTitle, EntityName, DisplayOrder, IsVisible, LayoutTemplate, WorkflowJson, IsPublic, IsActive, CreatedAt, IsDeleted)
    VALUES (@Dashboard, 'Welcome', 'AdminHome', -2, 1, 5,
            N'{"events":{"OnLoad":[{"action":"callApi","url":"' + @AdminHome + N'","httpMethod":"GET","bindAs":"object"}]}}', 0, 1, @Now, 0);
    SET @Welcome = SCOPE_IDENTITY();
    /* No name comes back for Admin, so the placeholder shows: "Welcome back, Admin". */
    INSERT dbo.PageField (PageSectionId, FieldName, FieldType, Placeholder, EntityFieldName, DisplayOrder, IsRequired, IsVisible, IsReadOnly, Row, Width, IsActive, CreatedAt, IsDeleted)
    VALUES (@Welcome, 'Welcome back,', 2, 'Admin', 'adminName', 1, 0, 1, 1, 1, 12, 1, @Now, 0);
END

DECLARE @Tiles int = (SELECT Id FROM dbo.PageSection WHERE FeaturePageId = @Dashboard AND PageTitle = 'Partners' AND IsDeleted = 0);
IF @Tiles IS NULL
BEGIN
    INSERT dbo.PageSection (FeaturePageId, PageTitle, EntityName, DisplayOrder, IsVisible, LayoutTemplate, WorkflowJson, IsPublic, IsActive, CreatedAt, IsDeleted)
    VALUES (@Dashboard, 'Partners', 'AdminHome', -1, 1, 7,
            N'{"events":{"OnLoad":[{"action":"callApi","url":"' + @AdminHome + N'","httpMethod":"GET","bindAs":"object"}]}}', 0, 1, @Now, 0);
    SET @Tiles = SCOPE_IDENTITY();
    /* A tile: the label, its page (Value), its icon (Placeholder) and its note from the admin home (Tooltip). */
    INSERT dbo.PageField (PageSectionId, FieldName, FieldType, Placeholder, EntityFieldName, Tooltip, Value, DisplayOrder, IsRequired, IsVisible, IsReadOnly, Row, Width, IsActive, CreatedAt, IsDeleted)
    VALUES (@Tiles, 'Field Partners',     60, 'fas fa-motorcycle',     'FieldPartnersTile',  '{counts.fieldPartnerCount} partners',     'field-partners',   1, 0, 1, 1, 1, 6, 1, @Now, 0),
           (@Tiles, 'Apartment Partners', 60, 'fas fa-building',       'ApartmentsTile',     '{counts.apartmentPartnerCount} partners', 'admin/apartments', 2, 0, 1, 1, 1, 6, 1, @Now, 0),
           (@Tiles, 'Brand Partners',     60, 'fas fa-bullhorn',       'BrandsTile',         '{counts.brandPartnerCount} brands',       'admin/approvals',  3, 0, 1, 1, 2, 6, 1, @Now, 0),
           (@Tiles, 'All Tasks',          60, 'fas fa-clipboard-list', 'TasksTile',          '{todayProgress.total} today',             'admin/tasks',      4, 0, 1, 1, 2, 6, 1, @Now, 0);
END

/* The tiles show the counts, so the old block is hidden (kept, for the undo). */
UPDATE dbo.PageSection SET IsVisible = 0, ModifiedAt = @Now WHERE Id = @Counts AND IsVisible = 1;

DECLARE @Progress int = (SELECT Id FROM dbo.PageSection WHERE FeaturePageId = @Dashboard AND PageTitle = 'Field partner activity' AND LayoutTemplate = 6 AND IsDeleted = 0);
IF @Progress IS NULL
BEGIN
    INSERT dbo.PageSection (FeaturePageId, PageTitle, EntityName, DisplayOrder, IsVisible, LayoutTemplate, WorkflowJson, IsPublic, IsActive, CreatedAt, IsDeleted)
    VALUES (@Dashboard, 'Field partner activity', 'TaskProgress', 1, 1, 6,
            N'{"events":{"OnLoad":[{"action":"callApi","url":"' + @AdminHome + N'","httpMethod":"GET","resultPath":"todayProgress","bindAs":"object"}]}}', 0, 1, @Now, 0);
    SET @Progress = SCOPE_IDENTITY();
    INSERT dbo.PageField (PageSectionId, FieldName, FieldType, EntityFieldName, DisplayOrder, IsRequired, IsVisible, IsReadOnly, Row, Width, IsActive, CreatedAt, IsDeleted)
    VALUES (@Progress, 'Completed', 2, 'Completed', 1, 0, 1, 1, 1, 6, 1, @Now, 0),
           (@Progress, 'Tasks', 2, 'Total', 2, 0, 1, 1, 1, 6, 1, @Now, 0),
           (@Progress, 'Progress', 47, 'Percent', 3, 0, 1, 1, 2, 12, 1, @Now, 0);
END

/* Today's tasks (the old activity list): cards with the task, its partner and a status badge; the map field is hidden. */
UPDATE dbo.PageSection SET PageTitle = 'Today''s tasks', LayoutTemplate = 8, DisplayOrder = 2,
       WorkflowJson = N'{"events":{"OnLoad":[{"action":"callApi","url":"' + @AdminHome + N'","httpMethod":"GET","resultPath":"liveLocations","bindAs":"list"}]},"list":{"refresh":false,"emptyText":"No field partner tasks today"}}',
       ModifiedAt = @Now
WHERE Id = @Activity AND (PageTitle <> 'Today''s tasks' OR ISNULL(LayoutTemplate, 0) <> 8);
UPDATE dbo.PageField SET IsVisible = 0, ModifiedAt = @Now WHERE PageSectionId = @Activity AND EntityFieldName = 'LiveLocation' AND IsVisible = 1;
DECLARE @a TABLE (E nvarchar(100), N nvarchar(100), O int);
INSERT @a VALUES ('Title','Task',1), ('FieldPartnerName','Partner',2), ('Status','Status',3);
INSERT dbo.PageField (PageSectionId, FieldName, FieldType, EntityFieldName, OptionsJson, DisplayOrder, IsRequired, IsVisible, IsReadOnly, Row, Width, IsActive, CreatedAt, IsDeleted)
SELECT @Activity, a.N, 2, a.E, CASE WHEN a.E = 'Status' THEN @TaskStatus END, a.O, 0, 1, 1, a.O, 12, 1, @Now, 0 FROM @a a
WHERE NOT EXISTS (SELECT 1 FROM dbo.PageField x WHERE x.PageSectionId = @Activity AND x.EntityFieldName = a.E AND x.IsDeleted = 0);

/* ---------- New Admin pages ---------- */
DECLARE @p TABLE (Slug nvarchar(256), Title nvarchar(256), Entity nvarchar(100), Ord int);
INSERT @p VALUES ('admin/tasks', 'All Tasks', 'PartnerTask', 3), ('admin/apartments', 'Apartments', 'Apartments', 4);
INSERT dbo.FeaturePage (ProductFeatureId, Slug, PageTitle, Description, EntityName, DisplayOrder, IsVisible, LayoutTemplate, IsPublic, SaveConfigJson, WorkflowJson, ShowInMenu,
                        Version, AccessRoles, MetaTitle, MetaDescription, MetaKeywords, WorkflowStage, WorkflowStatus, RequiresApproval, IsEditableInStage, ParentPageId, IsActive, CreatedAt, IsDeleted)
SELECT @AdminFeature, p.Slug, p.Title, p.Title, p.Entity, p.Ord, 1, t.LayoutTemplate, 0, NULL, NULL, t.ShowInMenu,
       t.Version, t.AccessRoles, NULL, NULL, NULL, t.WorkflowStage, t.WorkflowStatus, t.RequiresApproval, t.IsEditableInStage, NULL, 1, @Now, 0
FROM @p p CROSS JOIN (SELECT * FROM dbo.FeaturePage WHERE Id = @Dashboard) t
WHERE NOT EXISTS (SELECT 1 FROM dbo.FeaturePage x JOIN dbo.ProductFeature f ON f.Id = x.ProductFeatureId WHERE f.ProductId = @ProductId AND x.Slug = p.Slug AND x.IsDeleted = 0);
DECLARE @TasksPage int = (SELECT Id FROM dbo.FeaturePage WHERE ProductFeatureId = @AdminFeature AND Slug = 'admin/tasks' AND IsDeleted = 0),
        @AptsPage int = (SELECT Id FROM dbo.FeaturePage WHERE ProductFeatureId = @AdminFeature AND Slug = 'admin/apartments' AND IsDeleted = 0);

IF NOT EXISTS (SELECT 1 FROM dbo.PageSection WHERE FeaturePageId = @TasksPage AND IsDeleted = 0)
BEGIN
    INSERT dbo.PageSection (FeaturePageId, PageTitle, EntityName, DisplayOrder, IsVisible, LayoutTemplate, WorkflowJson, IsPublic, IsActive, CreatedAt, IsDeleted)
    VALUES (@TasksPage, 'Tasks', 'PartnerTask', 1, 1, 8,
            N'{"events":{"OnLoad":[{"action":"callApi","url":"/api/product/partnertask/GetAll","httpMethod":"GET","bindAs":"list"}]},'
          + N'"list":{"search":true,"emptyText":"No partner tasks yet","tabs":[{"label":"Today","field":"scheduledDate","date":"today"},'
          + N'{"label":"Upcoming","field":"scheduledDate","date":"upcoming","except":{"status":"Completed"}},{"label":"Completed","field":"status","values":["Completed"]}]}}', 0, 1, @Now, 0);
    DECLARE @TasksSection int = SCOPE_IDENTITY();
    INSERT dbo.PageField (PageSectionId, FieldName, FieldType, EntityFieldName, OptionsJson, DisplayOrder, IsRequired, IsVisible, IsReadOnly, Row, Width, IsActive, CreatedAt, IsDeleted)
    VALUES (@TasksSection, 'Location', 1, 'Location', NULL, 1, 0, 1, 1, 1, 3, 1, @Now, 0),
           (@TasksSection, 'Task', 1, 'Title', NULL, 2, 0, 1, 1, 1, 3, 1, @Now, 0),
           (@TasksSection, 'Date', 7, 'ScheduledDate', NULL, 3, 0, 1, 1, 1, 3, 1, @Now, 0),
           (@TasksSection, 'Status', 1, 'Status', @TaskStatus, 4, 0, 1, 1, 1, 3, 1, @Now, 0);
END

IF NOT EXISTS (SELECT 1 FROM dbo.PageSection WHERE FeaturePageId = @AptsPage AND IsDeleted = 0)
BEGIN
    INSERT dbo.PageSection (FeaturePageId, PageTitle, EntityName, DisplayOrder, IsVisible, LayoutTemplate, WorkflowJson, IsPublic, IsActive, CreatedAt, IsDeleted)
    VALUES (@AptsPage, 'Apartments', 'Apartments', 1, 1, 8,
            N'{"events":{"OnLoad":[{"action":"callApi","url":"/api/product/apartments/GetAll","httpMethod":"GET","bindAs":"list"}]},"list":{"search":true,"emptyText":"No apartments yet"}}', 0, 1, @Now, 0);
    DECLARE @AptsSection int = SCOPE_IDENTITY();
    INSERT dbo.PageField (PageSectionId, FieldName, FieldType, EntityFieldName, DisplayOrder, IsRequired, IsVisible, IsReadOnly, Row, Width, IsActive, CreatedAt, IsDeleted)
    VALUES (@AptsSection, 'Apartment', 1, 'ApartmentName', 1, 0, 1, 1, 1, 6, 1, @Now, 0),
           (@AptsSection, 'City', 1, 'City', 2, 0, 1, 1, 1, 6, 1, @Now, 0),
           (@AptsSection, 'Contact', 1, 'ContactPerson', 3, 0, 1, 1, 2, 6, 1, @Now, 0),
           (@AptsSection, 'Phone', 13, 'ContactNumber', 4, 0, 1, 1, 2, 6, 1, @Now, 0),
           (@AptsSection, 'Charges', 41, 'BookingCharges', 5, 0, 1, 1, 3, 6, 1, @Now, 0);
END

/* ---------- Field Partners list: an Active / Pending / Rejected badge, as on the deck ---------- */
DECLARE @PartnerList int = (SELECT s.Id FROM dbo.PageSection s JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId
                             WHERE f.ProductId = @ProductId AND p.Slug = 'field-partners' AND s.PageTitle = 'Partner list' AND s.IsDeleted = 0 AND p.IsDeleted = 0);
INSERT dbo.PageField (PageSectionId, FieldName, FieldType, EntityFieldName, OptionsJson, DisplayOrder, IsRequired, IsVisible, IsReadOnly, Row, Width, IsActive, CreatedAt, IsDeleted)
SELECT @PartnerList, 'Status', 1, 'ApprovalStatus',
       N'[{"Text":"Active","Value":"Approved","Style":"success"},{"Text":"Pending","Value":"Pending","Style":"warning"},{"Text":"Rejected","Value":"Rejected","Style":"danger"}]',
       5, 0, 1, 1, 1, 3, 1, @Now, 0
WHERE @PartnerList IS NOT NULL
  AND NOT EXISTS (SELECT 1 FROM dbo.PageField x WHERE x.PageSectionId = @PartnerList AND x.EntityFieldName = 'ApprovalStatus' AND x.IsDeleted = 0);

/* ---------- Menus ---------- */
/* Portal (2): All Tasks and Apartments join the Admin group. */
DECLARE @PortalAdmin int = (SELECT Id FROM dbo.ProductNavigation WHERE ProductId = @ProductId AND Platform = 2 AND ParentId IS NULL AND Name = 'Admin' AND IsDeleted = 0);
INSERT dbo.ProductNavigation (ProductId, Platform, ParentId, NavigationType, NavigationGroup, Name, Icon, Route, DisplayOrder, IsVisible, IsActive, ProductFeatureId, FeaturePageId, CreatedAt, IsDeleted)
SELECT @ProductId, 2, @PortalAdmin, 2, 2, v.Name, v.Icon, v.Route, v.Ord, 1, 1, @AdminFeature, v.PageId, @Now, 0
FROM (VALUES ('All Tasks', 'tasks', 'admin/tasks', 4, @TasksPage), ('Apartments', 'building', 'admin/apartments', 5, @AptsPage)) v(Name, Icon, Route, Ord, PageId)
WHERE @PortalAdmin IS NOT NULL
  AND NOT EXISTS (SELECT 1 FROM dbo.ProductNavigation x WHERE x.ProductId = @ProductId AND x.Platform = 2 AND x.Route = v.Route AND x.IsDeleted = 0);

/* Phone (3): an Admin group before the partner groups, so it fills the Admin's bottom bar first. */
DECLARE @MobileAdmin int = (SELECT Id FROM dbo.ProductNavigation WHERE ProductId = @ProductId AND Platform = 3 AND ParentId IS NULL AND Name = 'Admin' AND IsDeleted = 0);
IF @MobileAdmin IS NULL
BEGIN
    INSERT dbo.ProductNavigation (ProductId, Platform, ParentId, NavigationType, NavigationGroup, Name, Icon, Route, DisplayOrder, IsVisible, IsActive, CreatedAt, IsDeleted)
    VALUES (@ProductId, 3, NULL, 1, 2, 'Admin', 'shield', NULL, 1, 1, 1, @Now, 0);
    SET @MobileAdmin = SCOPE_IDENTITY();
END
DECLARE @PartnersFeature int = (SELECT Id FROM dbo.ProductFeature WHERE ProductId = @ProductId AND FeatureCode = 'field-partners' AND IsDeleted = 0);
DECLARE @PartnersPage int = (SELECT p.Id FROM dbo.FeaturePage p WHERE p.ProductFeatureId = @PartnersFeature AND p.Slug = 'field-partners' AND p.IsDeleted = 0);
DECLARE @ApprovalsPage int = (SELECT p.Id FROM dbo.FeaturePage p WHERE p.ProductFeatureId = @AdminFeature AND p.Slug = 'admin/approvals' AND p.IsDeleted = 0);
INSERT dbo.ProductNavigation (ProductId, Platform, ParentId, NavigationType, NavigationGroup, Name, Icon, Route, DisplayOrder, IsVisible, IsActive, ProductFeatureId, FeaturePageId, CreatedAt, IsDeleted)
SELECT @ProductId, 3, @MobileAdmin, 2, 2, v.Name, v.Icon, v.Route, v.Ord, 1, 1, v.Feature, v.PageId, @Now, 0
FROM (VALUES ('Dashboard', 'home', 'admin/dashboard', 1, @AdminFeature, @Dashboard),
             ('Partners', 'users', 'field-partners', 2, @PartnersFeature, @PartnersPage),
             ('Tasks', 'tasks', 'admin/tasks', 3, @AdminFeature, @TasksPage),
             ('Apartments', 'building', 'admin/apartments', 4, @AdminFeature, @AptsPage),
             ('Approvals', 'check', 'admin/approvals', 5, @AdminFeature, @ApprovalsPage)) v(Name, Icon, Route, Ord, Feature, PageId)
WHERE NOT EXISTS (SELECT 1 FROM dbo.ProductNavigation x WHERE x.ParentId = @MobileAdmin AND x.Route = v.Route AND x.IsDeleted = 0);

COMMIT;

SELECT 'dashboard' AS part, COUNT(*) AS sections FROM dbo.PageSection WHERE FeaturePageId = @Dashboard AND IsDeleted = 0 AND IsVisible = 1
UNION ALL SELECT 'new pages', COUNT(*) FROM dbo.FeaturePage WHERE Id IN (@TasksPage, @AptsPage)
UNION ALL SELECT 'phone admin menu', COUNT(*) FROM dbo.ProductNavigation WHERE ParentId = @MobileAdmin AND IsDeleted = 0;

/* When this ran: the undo below removes only rows created at or after this time. */
SELECT CONVERT(nvarchar(40), @Now, 127) AS ran_at;

/* ---------- Undo ----------
   Runs on its own (it declares everything it uses). Set @Since to the ran_at the first run printed (or a time just
   before it); only rows this script created at or after @Since are removed, so anything that existed before stays.
   Rows are soft-deleted (IsDeleted = 1), as elsewhere in these scripts. The changes made to rows that already
   existed are put back to the values they had on dev before the first run (checked against a backup, 24 Dec 2026):
   the "Partner counts" block visible again, the map field visible again, and the activity list back to
   "Field partner activity", order 2, no layout, its old data call. Afterwards, publish and pin a new version:
   the live app reads the published version, so an undo shows only after that.

DECLARE @Since datetimeoffset = '2026-12-24T00:00:00+00:00';   -- set this
DECLARE @ProductId int = (SELECT Id FROM dbo.Product WHERE Code = 'KONNET' AND IsDeleted = 0);
DECLARE @AdminFeature int = (SELECT Id FROM dbo.ProductFeature WHERE ProductId = @ProductId AND FeatureCode = 'admin-dashboard' AND IsDeleted = 0);
DECLARE @Dashboard int = (SELECT Id FROM dbo.FeaturePage WHERE ProductFeatureId = @AdminFeature AND Slug = 'admin/dashboard' AND IsDeleted = 0);
DECLARE @Activity int = (SELECT Id FROM dbo.PageSection WHERE FeaturePageId = @Dashboard AND WorkflowJson LIKE '%liveLocations%' AND IsDeleted = 0);
DECLARE @Counts int = (SELECT Id FROM dbo.PageSection WHERE FeaturePageId = @Dashboard AND PageTitle = 'Partner counts' AND IsDeleted = 0);
DECLARE @Pages TABLE (Id int);
INSERT @Pages SELECT p.Id FROM dbo.FeaturePage p JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId
WHERE f.ProductId = @ProductId AND p.Slug IN ('admin/tasks', 'admin/apartments') AND p.CreatedAt >= @Since AND p.IsDeleted = 0;
DECLARE @Sections TABLE (Id int);
INSERT @Sections SELECT s.Id FROM dbo.PageSection s
WHERE s.IsDeleted = 0 AND s.CreatedAt >= @Since
  AND (s.FeaturePageId IN (SELECT Id FROM @Pages)
       OR (s.FeaturePageId = @Dashboard AND (s.PageTitle IN ('Welcome', 'Partners') OR (s.PageTitle = 'Field partner activity' AND s.LayoutTemplate = 6))));

SET XACT_ABORT ON;
BEGIN TRAN;
-- Menus: the phone's Admin group with its items, and the two portal items.
UPDATE n SET IsDeleted = 1, ModifiedAt = SYSDATETIMEOFFSET()
FROM dbo.ProductNavigation n
WHERE n.ProductId = @ProductId AND n.IsDeleted = 0 AND n.CreatedAt >= @Since
  AND ((n.Platform = 3 AND (n.Name = 'Admin' AND n.ParentId IS NULL
                            OR n.ParentId IN (SELECT Id FROM dbo.ProductNavigation WHERE ProductId = @ProductId AND Platform = 3 AND Name = 'Admin' AND ParentId IS NULL)))
       OR (n.Platform = 2 AND n.Route IN ('admin/tasks', 'admin/apartments')));
-- Fields this script added: in its own sections, on the activity list, and the partners' status badge.
UPDATE f SET IsDeleted = 1, ModifiedAt = SYSDATETIMEOFFSET()
FROM dbo.PageField f JOIN dbo.PageSection s ON s.Id = f.PageSectionId JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId
WHERE f.IsDeleted = 0 AND f.CreatedAt >= @Since
  AND (f.PageSectionId IN (SELECT Id FROM @Sections)
       OR (f.PageSectionId = @Activity AND f.EntityFieldName IN ('Title', 'FieldPartnerName', 'Status'))
       OR (p.Slug = 'field-partners' AND s.PageTitle = 'Partner list' AND f.EntityFieldName = 'ApprovalStatus'));
UPDATE dbo.PageSection SET IsDeleted = 1, ModifiedAt = SYSDATETIMEOFFSET() WHERE Id IN (SELECT Id FROM @Sections);
UPDATE dbo.FeaturePage SET IsDeleted = 1, ModifiedAt = SYSDATETIMEOFFSET() WHERE Id IN (SELECT Id FROM @Pages);
-- Rows that existed before: back to their earlier values.
UPDATE dbo.PageField SET IsVisible = 1, ModifiedAt = SYSDATETIMEOFFSET() WHERE PageSectionId = @Activity AND EntityFieldName = 'LiveLocation' AND IsVisible = 0;
UPDATE dbo.PageSection SET PageTitle = 'Field partner activity', LayoutTemplate = NULL, DisplayOrder = 2, ModifiedAt = SYSDATETIMEOFFSET(),
       WorkflowJson = N'{"events":{"OnLoad":[{"action":"callApi","url":"/api/product/konnet/home/admin","httpMethod":"GET","resultPath":"liveLocations","bindAs":"list"}]}}'
WHERE Id = @Activity AND PageTitle = 'Today''s tasks';
UPDATE dbo.PageSection SET IsVisible = 1, ModifiedAt = SYSDATETIMEOFFSET() WHERE Id = @Counts AND IsVisible = 0;
COMMIT;
-- Then publish and pin a new version.
*/

/* Konnet draft metadata (PlatformDB): the Admin screens made in Studio's "Design by AI".
   1. Apartment changes (API PR 97): admin/apartment-changes, a list of what field partners changed, with "Mark reviewed".
   2. Partner type (API PR 96): a Type column and Make Trusted / Make Standard buttons on the Admin field partner list.
   3. Approve apartments (API PR 96): admin/apartment-approval, apartments waiting for approval, with Approve and Reject.
   Data only, nothing published. Idempotent (every row is looked up first), one transaction, no deletes.
   Needs the API with PRs 96 and 97 and both migrations (AddPartnerTypeApartmentApproval, AddApartmentChange) deployed
   BEFORE the snapshot made after this script is published, or the screens call missing endpoints.
   Who can open them: Admin only (a role access row on each new feature, which closes the pages to every other role).
   Menus: Portal, under the Admin category, and Mobile, in the shared APARTMENTS category (each role sees only the rows whose
   page it may open, so only Admin gets them). The Admin home gets a tile "Apartment changes" (the count needing attention)
   that opens the list. Undo: 02-konnet-admin-apartment-screens-revert.sql. */
SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;

DECLARE @ProductId int = (SELECT Id FROM dbo.Product WHERE Code = 'KONNET' AND IsDeleted = 0);
IF @ProductId IS NULL THROW 50001, 'No live product with code KONNET', 1;
DECLARE @Now datetimeoffset = SYSDATETIMEOFFSET();
DECLARE @AdminRole int = (SELECT Id FROM dbo.ProductRole WHERE ProductId = @ProductId AND RoleKey = 'Admin' AND IsDeleted = 0);
IF @AdminRole IS NULL THROW 50002, 'The Admin role of KONNET is missing', 1;
DECLARE @PortalAdmin int = (SELECT TOP 1 Id FROM dbo.ProductNavigation WHERE ProductId = @ProductId AND Platform = 2 AND NavigationType = 1 AND Name = 'Admin' AND IsDeleted = 0 ORDER BY Id);
IF @PortalAdmin IS NULL THROW 50003, 'The portal Admin menu category is missing (run konnet-admin-screens.sql first)', 1;
DECLARE @PartnerSection int = (SELECT TOP 1 s.Id FROM dbo.PageSection s JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId
                               WHERE f.ProductId = @ProductId AND s.IsDeleted = 0 AND s.WorkflowJson LIKE '%/api/product/konnet/partners"%' AND s.WorkflowJson LIKE '%"bindAs":"list"%' ORDER BY s.Id);
DECLARE @MobileApartments int = (SELECT TOP 1 Id FROM dbo.ProductNavigation WHERE ProductId = @ProductId AND Platform = 3 AND NavigationType = 1 AND Name = 'APARTMENTS' AND IsDeleted = 0 ORDER BY Id);
IF @MobileApartments IS NULL THROW 50008, 'The mobile APARTMENTS menu category is missing (run konnet-role-menus.sql first)', 1;
IF @PartnerSection IS NULL THROW 50004, 'The Admin field partner list section is missing', 1;
IF ISJSON((SELECT WorkflowJson FROM dbo.PageSection WHERE Id = @PartnerSection)) <> 1 THROW 50005, 'The field partner list workflow is not valid JSON', 1;

DECLARE @ChangesWorkflow nvarchar(max) = N'{"events":{"OnLoad":[{"action":"callApi","url":"/api/product/konnet/apartment-changes?status=attention","httpMethod":"GET","bindAs":"list"}]},"rowActions":[{"key":"review","label":"Mark reviewed","style":"success","httpMethod":"POST","url":"/api/product/konnet/apartment-changes/{{Row.id}}/review","body":{}}],"list":{"search":true,"emptyText":"Nothing needs your attention"},"section":{"cssClass":"konnet-admin konnet-panel"}}';
/* The server answers 400 to a POST with a JSON content type and no body, so every POST button sends an empty object. */
DECLARE @ApprovalWorkflow nvarchar(max) = N'{"events":{"OnLoad":[{"action":"callApi","url":"/api/product/Apartments/pending","httpMethod":"GET","bindAs":"list"}]},"rowActions":[{"key":"approve","label":"Approve","style":"success","httpMethod":"POST","url":"/api/product/Apartments/{{Row.id}}/approve","body":{}},{"key":"reject","label":"Reject","style":"danger","httpMethod":"POST","url":"/api/product/Apartments/{{Row.id}}/reject","body":{},"confirm":"Reject this apartment?"}],"list":{"search":true,"emptyText":"No apartments waiting for approval"},"section":{"cssClass":"konnet-admin konnet-panel"}}';
IF ISJSON(@ChangesWorkflow) <> 1 OR ISJSON(@ApprovalWorkflow) <> 1 THROW 50006, 'A workflow in this script is not valid JSON', 1;

DECLARE @Specs TABLE (Code nvarchar(100), FeatureName nvarchar(200), Description nvarchar(500), Slug nvarchar(256), PageTitle nvarchar(256), EntityName nvarchar(256),
                      SectionTitle nvarchar(256), Workflow nvarchar(max), MenuName nvarchar(200), MenuIcon nvarchar(100), MenuOrder int);
INSERT @Specs VALUES
 ('apartment-changes',  N'Apartment changes',  N'What field partners changed on apartments.', 'admin/apartment-changes',  N'Apartment changes', 'ApartmentChange', N'Changes to review',   @ChangesWorkflow,  N'Apartment changes',  N'edit',        95),
 ('apartment-approval', N'Apartment approval', N'Apartments waiting for an admin.',           'admin/apartment-approval', N'Approve apartments', 'Apartments',     N'Waiting for approval', @ApprovalWorkflow, N'Approve apartments', N'check-circle', 96);

BEGIN TRAN;

DECLARE @Code nvarchar(100), @FeatureName nvarchar(200), @Desc nvarchar(500), @Slug nvarchar(256), @PageTitle nvarchar(256), @Entity nvarchar(256),
        @SectionTitle nvarchar(256), @Wf nvarchar(max), @MenuName nvarchar(200), @MenuIcon nvarchar(100), @MenuOrder int;
DECLARE spec CURSOR LOCAL FAST_FORWARD FOR SELECT Code, FeatureName, Description, Slug, PageTitle, EntityName, SectionTitle, Workflow, MenuName, MenuIcon, MenuOrder FROM @Specs;
OPEN spec;
FETCH NEXT FROM spec INTO @Code, @FeatureName, @Desc, @Slug, @PageTitle, @Entity, @SectionTitle, @Wf, @MenuName, @MenuIcon, @MenuOrder;
WHILE @@FETCH_STATUS = 0
BEGIN
    /* Feature */
    DECLARE @Feature int = (SELECT Id FROM dbo.ProductFeature WHERE ProductId = @ProductId AND FeatureCode = @Code AND IsDeleted = 0);
    IF @Feature IS NULL
    BEGIN
        INSERT dbo.ProductFeature (ProductId, FeatureName, FeatureMenu, Description, FeatureCode, FeatureType, DefaultRoute, DefaultPageId, IsCustomizable, FeatureOrder, HasFeatureMenu, IsActive, IsDeleted, CreatedAt)
        VALUES (@ProductId, @FeatureName, @FeatureName, @Desc, @Code, 'List', @Slug, 0, 0,
                (SELECT ISNULL(MAX(FeatureOrder), 0) + 10 FROM dbo.ProductFeature WHERE ProductId = @ProductId AND IsDeleted = 0), 1, 1, 0, @Now);
        SET @Feature = SCOPE_IDENTITY();
    END

    /* Page */
    DECLARE @Page int = (SELECT Id FROM dbo.FeaturePage WHERE ProductFeatureId = @Feature AND Slug = @Slug AND IsDeleted = 0);
    IF @Page IS NULL
    BEGIN
        INSERT dbo.FeaturePage (ProductFeatureId, Slug, PageTitle, Description, EntityName, DisplayOrder, IsVisible, IsPublic, ShowInMenu, RequiresApproval, IsEditableInStage, IsActive, IsDeleted, CreatedAt)
        VALUES (@Feature, @Slug, @PageTitle, @Desc, @Entity, 1, 1, 0, 1, 0, 0, 1, 0, @Now);
        SET @Page = SCOPE_IDENTITY();
    END
    UPDATE dbo.ProductFeature SET DefaultPageId = @Page, ModifiedAt = @Now WHERE Id = @Feature AND DefaultPageId = 0;

    /* Section: a list of what the API returns (layout 8). A section that exists is left as it is. */
    DECLARE @Section int = (SELECT Id FROM dbo.PageSection WHERE FeaturePageId = @Page AND PageTitle = @SectionTitle AND IsDeleted = 0);
    IF @Section IS NULL
    BEGIN
        INSERT dbo.PageSection (FeaturePageId, PageTitle, EntityName, DisplayOrder, IsVisible, LayoutTemplate, WorkflowJson, IsPublic, IsActive, CreatedAt, IsDeleted)
        VALUES (@Page, @SectionTitle, @Entity, 1, 1, 8, @Wf, 0, 1, @Now, 0);
        SET @Section = SCOPE_IDENTITY();
    END

    /* Menu: portal, under Admin */
    IF NOT EXISTS (SELECT 1 FROM dbo.ProductNavigation WHERE ProductId = @ProductId AND Platform = 2 AND Route = @Slug AND IsDeleted = 0)
        INSERT dbo.ProductNavigation (ProductId, Platform, ParentId, NavigationType, NavigationGroup, Name, Icon, Route, DisplayOrder, IsVisible, IsActive, ProductFeatureId, FeaturePageId, CreatedAt, IsDeleted)
        VALUES (@ProductId, 2, @PortalAdmin, 2, 2, @MenuName, @MenuIcon, @Slug, @MenuOrder, 1, 1, @Feature, @Page, @Now, 0);

    /* Menu: mobile, in the shared APARTMENTS category */
    IF NOT EXISTS (SELECT 1 FROM dbo.ProductNavigation WHERE ProductId = @ProductId AND Platform = 3 AND Route = @Slug AND IsDeleted = 0)
        INSERT dbo.ProductNavigation (ProductId, Platform, ParentId, NavigationType, NavigationGroup, Name, Icon, Route, DisplayOrder, IsVisible, IsActive, ProductFeatureId, FeaturePageId, CreatedAt, IsDeleted)
        VALUES (@ProductId, 3, @MobileApartments, 2, 2, @MenuName, @MenuIcon, @Slug, @MenuOrder - 90, 1, 1, @Feature, @Page, @Now, 0);

    /* Access: Admin only. A page that a role is attached to is closed to every other role. */
    IF NOT EXISTS (SELECT 1 FROM dbo.ProductRoleAccess WHERE ProductRoleId = @AdminRole AND ProductFeatureId = @Feature AND FeaturePageId IS NULL)
        INSERT dbo.ProductRoleAccess (ProductRoleId, ProductFeatureId, FeaturePageId, CanEdit, CreatedAt) VALUES (@AdminRole, @Feature, NULL, 1, @Now);

    FETCH NEXT FROM spec INTO @Code, @FeatureName, @Desc, @Slug, @PageTitle, @Entity, @SectionTitle, @Wf, @MenuName, @MenuIcon, @MenuOrder;
END
CLOSE spec; DEALLOCATE spec;

/* Columns of the two lists. Looked up by section and property, so a second run adds nothing. */
DECLARE @Cols TABLE (Slug nvarchar(256), Title nvarchar(200), Prop nvarchar(200), FieldType int, Ord int);
INSERT @Cols VALUES
 ('admin/apartment-changes', N'Apartment', 'apartmentName', 1, 1), ('admin/apartment-changes', N'What changed', 'summary', 1, 2),
 ('admin/apartment-changes', N'Changed by', 'changedByName', 1, 3), ('admin/apartment-changes', N'Role', 'changedByRole', 1, 4),
 ('admin/apartment-changes', N'When', 'changedAt', 9, 5),
 ('admin/apartment-approval', N'Apartment', 'apartmentName', 1, 1), ('admin/apartment-approval', N'City', 'city', 1, 2),
 ('admin/apartment-approval', N'Contact', 'contactPerson', 1, 3), ('admin/apartment-approval', N'Phone', 'contactNumber', 1, 4);
INSERT dbo.PageField (PageSectionId, FieldName, FieldType, EntityFieldName, DisplayOrder, IsRequired, IsVisible, IsReadOnly, Row, Width, IsActive, CreatedAt, IsDeleted)
SELECT s.Id, c.Title, c.FieldType, c.Prop, c.Ord, 0, 1, 1, 1, 12, 1, @Now, 0
FROM @Cols c
JOIN dbo.FeaturePage p ON p.Slug = c.Slug AND p.IsDeleted = 0
JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId AND f.ProductId = @ProductId AND f.IsDeleted = 0
JOIN dbo.PageSection s ON s.FeaturePageId = p.Id AND s.IsDeleted = 0
WHERE NOT EXISTS (SELECT 1 FROM dbo.PageField x WHERE x.PageSectionId = s.Id AND x.EntityFieldName = c.Prop AND x.IsDeleted = 0);

/* Partner type: a Type column, and two buttons added to the list's existing rowActions (its events and options stay as they are). */
IF NOT EXISTS (SELECT 1 FROM dbo.PageField WHERE PageSectionId = @PartnerSection AND EntityFieldName = 'partnerType' AND IsDeleted = 0)
    INSERT dbo.PageField (PageSectionId, FieldName, FieldType, EntityFieldName, DisplayOrder, IsRequired, IsVisible, IsReadOnly, Row, Width, IsActive, CreatedAt, IsDeleted)
    VALUES (@PartnerSection, N'Type', 1, 'partnerType', 90, 0, 1, 1, 1, 12, 1, @Now, 0);

DECLARE @PartnerWf nvarchar(max) = (SELECT WorkflowJson FROM dbo.PageSection WHERE Id = @PartnerSection);
DECLARE @Trusted nvarchar(max) = N'{"key":"make-trusted","label":"Make Trusted","style":"success","httpMethod":"PUT","url":"/api/product/FieldPartner/{{Row.id}}/type","body":{"partnerType":"Trusted"},"hideWhen":{"partnerType":"Trusted"}}';
DECLARE @Standard nvarchar(max) = N'{"key":"make-standard","label":"Make Standard","httpMethod":"PUT","url":"/api/product/FieldPartner/{{Row.id}}/type","body":{"partnerType":"Standard"},"hideWhen":{"partnerType":"Standard"},"confirm":"Make this partner Standard?"}';
IF JSON_QUERY(@PartnerWf, '$.rowActions') IS NULL
    SET @PartnerWf = JSON_MODIFY(@PartnerWf, '$.rowActions', JSON_QUERY(N'[]'));
IF @PartnerWf NOT LIKE N'%"key":"make-trusted"%'  SET @PartnerWf = JSON_MODIFY(@PartnerWf, 'append $.rowActions', JSON_QUERY(@Trusted));
IF @PartnerWf NOT LIKE N'%"key":"make-standard"%' SET @PartnerWf = JSON_MODIFY(@PartnerWf, 'append $.rowActions', JSON_QUERY(@Standard));
IF ISJSON(@PartnerWf) <> 1 THROW 50007, 'The partner list workflow would not be valid JSON; nothing was changed', 1;
UPDATE dbo.PageSection SET WorkflowJson = @PartnerWf, ModifiedAt = @Now WHERE Id = @PartnerSection AND WorkflowJson <> @PartnerWf;

/* Admin home: a tile with the number of changes needing attention, opening the list. Added to the "Partners" tiles section (Tiles 7). */
DECLARE @AdminFeature int = (SELECT Id FROM dbo.ProductFeature WHERE ProductId = @ProductId AND FeatureCode = 'admin-dashboard' AND IsDeleted = 0);
DECLARE @TilesSection int = (SELECT TOP 1 s.Id FROM dbo.PageSection s JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId
                             WHERE p.ProductFeatureId = @AdminFeature AND p.Slug = 'admin/dashboard' AND s.PageTitle = 'Partners' AND s.LayoutTemplate = 7 AND s.IsDeleted = 0 ORDER BY s.Id);
IF @TilesSection IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.PageField WHERE PageSectionId = @TilesSection AND EntityFieldName = 'ApartmentChangesTile' AND IsDeleted = 0)
    INSERT dbo.PageField (PageSectionId, FieldName, FieldType, Placeholder, EntityFieldName, Tooltip, Value, DisplayOrder, IsRequired, IsVisible, IsReadOnly, Row, Width, IsActive, CreatedAt, IsDeleted)
    VALUES (@TilesSection, N'Apartment changes', 60, 'fas fa-edit', 'ApartmentChangesTile', '{counts.apartmentChangesNeedingAttention} to review', 'admin/apartment-changes',
            ISNULL((SELECT MAX(DisplayOrder) FROM dbo.PageField WHERE PageSectionId = @TilesSection AND IsDeleted = 0), 0) + 1, 0, 1, 1, 3, 6, 1, @Now, 0);

COMMIT;

SELECT f.FeatureCode, f.Id AS featureId, f.DefaultPageId, p.Slug, (SELECT COUNT(*) FROM dbo.PageField x JOIN dbo.PageSection s ON s.Id = x.PageSectionId WHERE s.FeaturePageId = p.Id AND x.IsDeleted = 0) AS fields
FROM dbo.ProductFeature f JOIN dbo.FeaturePage p ON p.ProductFeatureId = f.Id WHERE f.ProductId = @ProductId AND f.FeatureCode IN ('apartment-changes', 'apartment-approval') AND f.IsDeleted = 0;

/* Konnet draft metadata (PlatformDB): the partner's live position on the Admin's Field Partner page, and a place for the
   Admin to set their own profile photo. Data only, no schema change, nothing published (publish Konnet afterwards).
   Idempotent, one transaction, with an undo block at the end. Run after docs/konnet-admin-partner-screens.sql (API PR 62),
   which made the Field Partner page.

   Needs the web's single-record map pins and header refresh after a save (web branch claude/record-map-and-photo); an
   older web shows the map section's empty text in place of the pin and keeps the old photo until the page is reloaded.

   1. Field Partner page (field-partners/{id}): a "Live location" section under the profile, a map of where the partner
      is now. It reads the "location" of GET /api/product/konnet/partners/{id}, which the API fills only while the
      partner shares their position on a task in progress; otherwise the section says so. The sections below it move
      down one place.
   2. Page "admin/profile" (feature admin-dashboard, Admin only, editable): "My photo", an image upload loaded from
      GET /api/product/profile/me and saved with PUT /api/product/profile/me/photo (API PR 61). The header picture
      follows it.
   3. "My profile" in both Admin menus (mobile and portal), after the other entries, so on a phone it is in the
      More menu that the header's picture also opens. */
SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;

DECLARE @ProductId int = (SELECT Id FROM dbo.Product WHERE Code = 'KONNET' AND IsDeleted = 0);
IF @ProductId IS NULL THROW 50001, 'No live product with code KONNET', 1;
DECLARE @Now datetimeoffset = SYSDATETIMEOFFSET();

DECLARE @Detail int = (SELECT p.Id FROM dbo.FeaturePage p JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId
                       WHERE f.ProductId = @ProductId AND p.Slug = 'field-partners/{id}' AND p.IsDeleted = 0 AND f.IsDeleted = 0);
IF @Detail IS NULL THROW 50002, 'Page field-partners/{id} not found (run konnet-admin-partner-screens.sql first)', 1;
DECLARE @AdminFeature int = (SELECT Id FROM dbo.ProductFeature WHERE ProductId = @ProductId AND FeatureCode = 'admin-dashboard' AND IsDeleted = 0);
IF @AdminFeature IS NULL THROW 50003, 'Feature admin-dashboard not found', 1;
DECLARE @AdminRole int = (SELECT Id FROM dbo.ProductRole WHERE ProductId = @ProductId AND RoleKey = 'Admin' AND IsDeleted = 0);
IF @AdminRole IS NULL THROW 50004, 'Role Admin not found', 1;
-- The Map field of the Field Partners page's "Live location" section is the pattern for the new map field.
DECLARE @MapPattern int = (SELECT TOP 1 fd.Id FROM dbo.PageField fd JOIN dbo.PageSection s ON s.Id = fd.PageSectionId
                           JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId
                           WHERE f.ProductId = @ProductId AND p.Slug = 'field-partners' AND s.PageTitle = 'Live location'
                             AND fd.FieldType = 63 AND fd.IsDeleted = 0 AND s.IsDeleted = 0 AND p.IsDeleted = 0 ORDER BY fd.Id);
IF @MapPattern IS NULL THROW 50005, 'The Live location map on Field Partners was not found (run konnet-maps-live.sql first)', 1;

BEGIN TRAN;

/* ---------- 1. Live location on the Field Partner page ---------- */
IF NOT EXISTS (SELECT 1 FROM dbo.PageSection WHERE FeaturePageId = @Detail AND PageTitle = 'Live location' AND IsDeleted = 0)
BEGIN
    -- Make room under the profile (DisplayOrder 0): Today, Today's tasks and All tasks move down one.
    UPDATE dbo.PageSection SET DisplayOrder = DisplayOrder + 1, ModifiedAt = @Now
    WHERE FeaturePageId = @Detail AND IsDeleted = 0 AND DisplayOrder >= 1;

    INSERT dbo.PageSection (FeaturePageId, PageTitle, EntityName, Description, DisplayOrder, IsVisible, LayoutTemplate, SaveConfigJson, WorkflowJson,
                            IsPublic, IsActive, CreatedAt, ModifiedAt, IsDeleted)
    VALUES (@Detail, 'Live location', 'FieldPartner', NULL, 1, 1, NULL, NULL,
            N'{"events":{"OnLoad":[{"action":"callApi","url":"/api/product/konnet/partners/{{Route.id}}","httpMethod":"GET","resultPath":"location","bindAs":"list"}]},"list":{"emptyText":"Their position shows here while they share it on a task in progress."}}',
            0, 1, @Now, @Now, 0);
    DECLARE @LiveSection int = SCOPE_IDENTITY();

    INSERT dbo.PageField (PageSectionId, FieldName, FieldType, Placeholder, EntityFieldName, Tooltip, Value, DisplayOrder, IsRequired, IsVisible, IsReadOnly,
                          Row, Width, CssClass, Style, OptionsJson, ValidationRulesJson, RenderConditionExpression, IsActive, CreatedAt, ModifiedAt, ModifiedBy, IsDeleted)
    SELECT @LiveSection, FieldName, FieldType, NULL, EntityFieldName, NULL, NULL, 0, 0, 1, 1,
           Row, Width, NULL, NULL, NULL, NULL, NULL, 1, @Now, @Now, ModifiedBy, 0
    FROM dbo.PageField WHERE Id = @MapPattern;
    PRINT '1. Live location added to the Field Partner page';
END

/* ---------- 2. The Admin's profile page ---------- */
IF NOT EXISTS (SELECT 1 FROM dbo.FeaturePage WHERE ProductFeatureId = @AdminFeature AND Slug = 'admin/profile' AND IsDeleted = 0)
BEGIN
    INSERT dbo.FeaturePage (ProductFeatureId, Slug, PageTitle, Description, EntityName, DisplayOrder, IsVisible, IsPublic, ShowInMenu,
                            RequiresApproval, IsEditableInStage, IsActive, IsDeleted, CreatedAt, SaveConfigJson)
    VALUES (@AdminFeature, 'admin/profile', 'My profile', 'The signed-in Admin''s own profile photo', 'AdminProfile', 50, 1, 0, 0, 0, 0, 1, 0, @Now,
            N'{"mode":"internal","url":"/api/product/profile/me/photo","httpMethod":"PUT","payloadSource":"page","payloadMap":{"photoFileId":"PhotoFileId"},"successMessage":"Photo saved"}');
    PRINT '2. Page admin/profile added';
END
DECLARE @ProfilePage int = (SELECT Id FROM dbo.FeaturePage WHERE ProductFeatureId = @AdminFeature AND Slug = 'admin/profile' AND IsDeleted = 0);

IF NOT EXISTS (SELECT 1 FROM dbo.PageSection WHERE FeaturePageId = @ProfilePage AND PageTitle = 'My photo' AND IsDeleted = 0)
    INSERT dbo.PageSection (FeaturePageId, PageTitle, EntityName, Description, DisplayOrder, IsVisible, LayoutTemplate, WorkflowJson,
                            IsPublic, IsActive, CreatedAt, ModifiedAt, IsDeleted)
    VALUES (@ProfilePage, 'My photo', 'AdminProfile', 'Shown in the app header. Use a square .jpg or .png.', 1, 1, NULL,
            N'{"events":{"OnLoad":[{"action":"callApi","url":"/api/product/profile/me","httpMethod":"GET","bindAs":"object"}]}}',
            0, 1, @Now, @Now, 0);
DECLARE @PhotoSection int = (SELECT Id FROM dbo.PageSection WHERE FeaturePageId = @ProfilePage AND PageTitle = 'My photo' AND IsDeleted = 0);

-- Field type 31 is ImageUpload: one file (no "multiple"), sent to api/product/files, its id saved as photoFileId.
IF NOT EXISTS (SELECT 1 FROM dbo.PageField WHERE PageSectionId = @PhotoSection AND EntityFieldName = 'PhotoFileId' AND IsDeleted = 0)
    INSERT dbo.PageField (PageSectionId, FieldName, FieldType, EntityFieldName, DisplayOrder, IsRequired, IsVisible, IsReadOnly, Row, Width,
                          ValidationRulesJson, IsActive, IsDeleted, CreatedAt)
    VALUES (@PhotoSection, N'Profile photo', 31, 'PhotoFileId', 1, 0, 1, 0, 1, 12,
            N'{"accept":".jpg,.jpeg,.png","maxSizeMb":5,"entity":"AdminProfile"}', 1, 0, @Now);

IF NOT EXISTS (SELECT 1 FROM dbo.ProductRoleAccess WHERE ProductRoleId = @AdminRole AND FeaturePageId = @ProfilePage)
    INSERT dbo.ProductRoleAccess (ProductRoleId, ProductFeatureId, FeaturePageId, CanEdit, CreatedAt)
    VALUES (@AdminRole, @AdminFeature, @ProfilePage, 1, @Now);

/* ---------- 3. "My profile" in both Admin menus ---------- */
INSERT dbo.ProductNavigation (ProductId, Platform, ParentId, NavigationType, NavigationGroup, Name, Icon, Route, DisplayOrder, IsVisible, IsActive,
                              ProductFeatureId, FeaturePageId, CreatedAt, IsDeleted)
SELECT @ProductId, h.Platform, h.ParentId, h.NavigationType, h.NavigationGroup, N'My profile', N'user', 'admin/profile', 20, 1, 1, @AdminFeature, @ProfilePage, @Now, 0
FROM dbo.ProductNavigation h
WHERE h.ProductId = @ProductId AND h.Route = 'admin/dashboard' AND h.IsDeleted = 0
  AND NOT EXISTS (SELECT 1 FROM dbo.ProductNavigation x WHERE x.ParentId = h.ParentId AND x.Route = 'admin/profile' AND x.IsDeleted = 0);
PRINT CONCAT('3. menu entries added: ', @@ROWCOUNT);

COMMIT;

SELECT s.DisplayOrder, s.PageTitle, COUNT(fd.Id) AS Fields FROM dbo.PageSection s
LEFT JOIN dbo.PageField fd ON fd.PageSectionId = s.Id AND fd.IsDeleted = 0
WHERE s.FeaturePageId IN (@Detail, @ProfilePage) AND s.IsDeleted = 0 GROUP BY s.FeaturePageId, s.DisplayOrder, s.PageTitle ORDER BY s.FeaturePageId, s.DisplayOrder;

/* ---------- Undo (run by hand; republish afterwards) ----------
SET XACT_ABORT ON;
BEGIN TRAN;
DECLARE @P int = (SELECT Id FROM dbo.Product WHERE Code = 'KONNET' AND IsDeleted = 0);
DECLARE @D int = (SELECT p.Id FROM dbo.FeaturePage p JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId WHERE f.ProductId = @P AND p.Slug = 'field-partners/{id}' AND p.IsDeleted = 0);
DECLARE @A int = (SELECT p.Id FROM dbo.FeaturePage p JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId WHERE f.ProductId = @P AND p.Slug = 'admin/profile' AND p.IsDeleted = 0);
IF EXISTS (SELECT 1 FROM dbo.PageSection WHERE FeaturePageId = @D AND PageTitle = 'Live location' AND IsDeleted = 0)
BEGIN
    UPDATE dbo.PageField SET IsDeleted = 1 WHERE PageSectionId IN (SELECT Id FROM dbo.PageSection WHERE FeaturePageId = @D AND PageTitle = 'Live location');
    UPDATE dbo.PageSection SET IsDeleted = 1 WHERE FeaturePageId = @D AND PageTitle = 'Live location';
    UPDATE dbo.PageSection SET DisplayOrder = DisplayOrder - 1 WHERE FeaturePageId = @D AND IsDeleted = 0 AND DisplayOrder >= 2;
END
UPDATE dbo.ProductNavigation SET IsDeleted = 1 WHERE ProductId = @P AND Route = 'admin/profile';
DELETE dbo.ProductRoleAccess WHERE FeaturePageId = @A;
UPDATE dbo.PageField SET IsDeleted = 1 WHERE PageSectionId IN (SELECT Id FROM dbo.PageSection WHERE FeaturePageId = @A);
UPDATE dbo.PageSection SET IsDeleted = 1 WHERE FeaturePageId = @A;
UPDATE dbo.FeaturePage SET IsDeleted = 1 WHERE Id = @A;
COMMIT;
*/

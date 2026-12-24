/* Konnet draft metadata (PlatformDB): consent page, live map for Admin, apartment pin and the Available Apartments map.
   Data only, nothing published. Idempotent, one transaction, undo block at the end. Run AFTER konnet-maps.sql, and the
   data parts that read the new columns / table only after the migrations AddFieldPartnerLocation and AddApartmentPosition
   are applied (the pages work without them but show no pins).

   1. Page "location" (feature partner-home, FieldPartner): says what is shared and when, and holds the switch. Saves with
      PUT /api/product/livelocation/me/consent. Its workflowJson "locationSharing" is what makes the web send the position
      (only while the switch is on and a task is In Progress or Check-in). It opens at route "location", from a
      "Share my location" row at the end of the Profile page (needs konnet-profile-and-menu.sql applied first).
   2. Admin "Field Partners" (page field-partners): a "Live location" section above the list, loaded from GET /api/product/livelocation.
   3. Add Apartment (page apartments/add, section "Basic info"): a "Pin the apartment's location" picker (Map field, posts Position).
      The Add Apartment form's other fields and its last step belong to the apartment photos work; this adds one field only.
   4. Available Apartments (page promote): a map of the listed apartments that have a position. */
SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;

DECLARE @ProductId int = (SELECT Id FROM dbo.Product WHERE Code = 'KONNET' AND IsDeleted = 0);
IF @ProductId IS NULL THROW 50001, 'No live product with code KONNET', 1;
DECLARE @Now datetimeoffset = SYSDATETIMEOFFSET();
DECLARE @FeatureId int = (SELECT Id FROM dbo.ProductFeature WHERE ProductId = @ProductId AND FeatureCode = 'partner-home' AND IsDeleted = 0);
IF @FeatureId IS NULL THROW 50002, 'Feature partner-home not found', 1;
DECLARE @FieldPartnerRole int = (SELECT Id FROM dbo.ProductRole WHERE ProductId = @ProductId AND RoleKey = 'FieldPartner' AND IsDeleted = 0);
IF @FieldPartnerRole IS NULL THROW 50004, 'Role FieldPartner not found', 1;

/* Finds a section by page slug and title. */
DECLARE @Sections TABLE (Slug nvarchar(256), Title nvarchar(256), Id int, LayoutTemplate int);
INSERT @Sections (Slug, Title, Id, LayoutTemplate)
SELECT v.Slug, v.Title, x.Id, x.LayoutTemplate
FROM (VALUES ('field-partners','Partner list'), ('apartments/add','Basic info'), ('promote','Available apartments')) v(Slug, Title)
OUTER APPLY (SELECT TOP 1 s.Id, s.LayoutTemplate FROM dbo.PageSection s JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId
             WHERE f.ProductId = @ProductId AND p.Slug = v.Slug AND s.PageTitle = v.Title AND s.IsDeleted = 0 AND p.IsDeleted = 0 ORDER BY s.Id) x;
DECLARE @Partners int = (SELECT Id FROM @Sections WHERE Slug = 'field-partners'),
        @PartnersTemplate int = (SELECT LayoutTemplate FROM @Sections WHERE Slug = 'field-partners'),
        @AddApartment int = (SELECT Id FROM @Sections WHERE Slug = 'apartments/add'),
        @Available int = (SELECT Id FROM @Sections WHERE Slug = 'promote');
IF @Partners IS NULL THROW 50010, 'Section Partner list (field-partners) not found', 1;
IF @AddApartment IS NULL THROW 50011, 'Section Basic info (apartments/add) not found', 1;
IF @Available IS NULL THROW 50012, 'Section Available apartments (promote) not found', 1;

BEGIN TRAN;

/* ---------- 1. Consent page ---------- */
IF NOT EXISTS (SELECT 1 FROM dbo.FeaturePage WHERE ProductFeatureId = @FeatureId AND Slug = 'location' AND IsDeleted = 0)
  INSERT dbo.FeaturePage (ProductFeatureId, Slug, PageTitle, Description, EntityName, DisplayOrder, IsVisible, IsPublic, ShowInMenu,
                          RequiresApproval, IsEditableInStage, IsActive, IsDeleted, CreatedAt, SaveConfigJson, WorkflowJson)
  VALUES (@FeatureId, 'location', 'Share my location', 'Let Admin see where you are while you work a task', 'FieldPartner', 25, 1, 0, 0, 0, 0, 1, 0, @Now,
          N'{"mode":"internal","url":"/api/product/livelocation/me/consent","httpMethod":"PUT","payloadSource":"page","payloadMap":{"granted":"sharing"},"successMessage":"Saved"}',
          N'{"locationSharing":{"statusUrl":"/api/product/livelocation/me","reportUrl":"/api/product/livelocation/me","everySeconds":60}}');
DECLARE @LocationPage int = (SELECT Id FROM dbo.FeaturePage WHERE ProductFeatureId = @FeatureId AND Slug = 'location' AND IsDeleted = 0);

IF NOT EXISTS (SELECT 1 FROM dbo.PageSection WHERE FeaturePageId = @LocationPage AND PageTitle = 'Location sharing' AND IsDeleted = 0)
  INSERT dbo.PageSection (FeaturePageId, PageTitle, Description, EntityName, DisplayOrder, LayoutTemplate, IsVisible, IsPublic, IsActive, IsDeleted, CreatedAt, WorkflowJson)
  VALUES (@LocationPage, 'Location sharing', 'What is shared, and when', 'FieldPartner', 1, 1, 1, 0, 1, 0, @Now,
          N'{"events":{"OnLoad":[{"action":"callApi","url":"/api/product/livelocation/me","httpMethod":"GET","bindAs":"object"}]}}');
DECLARE @LocationSection int = (SELECT Id FROM dbo.PageSection WHERE FeaturePageId = @LocationPage AND PageTitle = 'Location sharing' AND IsDeleted = 0);

/* Label (2) texts (PageField.Value holds at most 512 characters, so the explanation is two labels), then the switch (ToggleSwitch, 19). */
IF NOT EXISTS (SELECT 1 FROM dbo.PageField WHERE PageSectionId = @LocationSection AND EntityFieldName = 'About' AND IsDeleted = 0)
  INSERT dbo.PageField (PageSectionId, FieldName, FieldType, EntityFieldName, Value, DisplayOrder, IsRequired, IsVisible, IsReadOnly, Row, Width, IsActive, IsDeleted, CreatedAt)
  VALUES (@LocationSection, N'What is shared', 2, 'About',
          N'Your phone''s position, about once a minute, only while this app is open and one of your tasks is In Progress or Check-in. Only your Admin can see it.',
          1, 0, 1, 1, 1, 12, 1, 0, @Now);
IF NOT EXISTS (SELECT 1 FROM dbo.PageField WHERE PageSectionId = @LocationSection AND EntityFieldName = 'About2' AND IsDeleted = 0)
  INSERT dbo.PageField (PageSectionId, FieldName, FieldType, EntityFieldName, Value, DisplayOrder, IsRequired, IsVisible, IsReadOnly, Row, Width, IsActive, IsDeleted, CreatedAt)
  VALUES (@LocationSection, N'How long it is kept', 2, 'About2',
          N'Only your latest position is kept, never a trail. It is deleted when the task is done, when it is 10 minutes old, or when you switch this off. You can switch it off at any time.',
          2, 0, 1, 1, 2, 12, 1, 0, @Now);
IF NOT EXISTS (SELECT 1 FROM dbo.PageField WHERE PageSectionId = @LocationSection AND EntityFieldName = 'sharing' AND IsDeleted = 0)
  INSERT dbo.PageField (PageSectionId, FieldName, FieldType, EntityFieldName, Value, DisplayOrder, IsRequired, IsVisible, IsReadOnly, Row, Width, IsActive, IsDeleted, CreatedAt)
  VALUES (@LocationSection, N'Share my location while I work a task', 19, 'sharing', NULL, 3, 0, 1, 0, 3, 12, 1, 0, @Now);

IF NOT EXISTS (SELECT 1 FROM dbo.ProductRoleAccess WHERE ProductRoleId = @FieldPartnerRole AND ProductFeatureId = @FeatureId
               AND (FeaturePageId IS NULL OR FeaturePageId = 0 OR FeaturePageId = @LocationPage))
  INSERT dbo.ProductRoleAccess (ProductRoleId, ProductFeatureId, FeaturePageId, CanEdit, CreatedAt)
  VALUES (@FieldPartnerRole, @FeatureId, @LocationPage, 1, @Now);

/* A "Share my location" row (Button, 60, opening route "location") at the end of the Profile page's section. */
DECLARE @ProfileSection int = (SELECT TOP 1 s.Id FROM dbo.PageSection s JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId
                               WHERE p.ProductFeatureId = @FeatureId AND p.Slug = 'profile' AND s.PageTitle = 'My profile' AND s.IsDeleted = 0 AND p.IsDeleted = 0 ORDER BY s.Id);
IF @ProfileSection IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.PageField WHERE PageSectionId = @ProfileSection AND EntityFieldName = 'ShareLocation' AND IsDeleted = 0)
  INSERT dbo.PageField (PageSectionId, FieldName, FieldType, EntityFieldName, Value, DisplayOrder, IsRequired, IsVisible, IsReadOnly, Row, Width, IsActive, IsDeleted, CreatedAt)
  SELECT @ProfileSection, N'Share my location', 60, 'ShareLocation', 'location', ISNULL(MAX(DisplayOrder), 0) + 1, 0, 1, 1, ISNULL(MAX(Row), 0) + 1, 12, 1, 0, @Now
  FROM dbo.PageField WHERE PageSectionId = @ProfileSection AND IsDeleted = 0;

/* ---------- 2. Admin live map (rows: fieldPartnerName, taskTitle, latitude, longitude from the API) ---------- */
DECLARE @AdminPage int = (SELECT p.Id FROM dbo.FeaturePage p JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId WHERE f.ProductId = @ProductId AND p.Slug = 'field-partners' AND p.IsDeleted = 0);
IF NOT EXISTS (SELECT 1 FROM dbo.PageSection WHERE FeaturePageId = @AdminPage AND PageTitle = 'Live location' AND IsDeleted = 0)
BEGIN
  UPDATE dbo.PageSection SET DisplayOrder = DisplayOrder + 1, ModifiedAt = @Now WHERE FeaturePageId = @AdminPage AND IsDeleted = 0;
  INSERT dbo.PageSection (FeaturePageId, PageTitle, Description, EntityName, DisplayOrder, LayoutTemplate, IsVisible, IsPublic, IsActive, IsDeleted, CreatedAt, WorkflowJson)
  VALUES (@AdminPage, 'Live location', 'Partners sharing their location now', 'FieldPartner', 0, @PartnersTemplate, 1, 0, 1, 0, @Now,
          N'{"events":{"OnLoad":[{"action":"callApi","url":"/api/product/livelocation","httpMethod":"GET","bindAs":"list"}]},"list":{"refresh":"true"}}');
END;
DECLARE @LiveSection int = (SELECT Id FROM dbo.PageSection WHERE FeaturePageId = @AdminPage AND PageTitle = 'Live location' AND IsDeleted = 0);
IF NOT EXISTS (SELECT 1 FROM dbo.PageField WHERE PageSectionId = @LiveSection AND IsDeleted = 0)
BEGIN
  INSERT dbo.PageField (PageSectionId, FieldName, FieldType, EntityFieldName, DisplayOrder, IsRequired, IsVisible, IsReadOnly, Row, Width, IsActive, IsDeleted, CreatedAt)
  VALUES (@LiveSection, 'Map', 63, 'Map', 0, 0, 1, 1, 0, 12, 1, 0, @Now),
         (@LiveSection, 'Partner', 2, 'fieldPartnerName', 1, 0, 1, 1, 1, 6, 1, 0, @Now),
         (@LiveSection, 'Task', 2, 'taskTitle', 2, 0, 1, 1, 1, 6, 1, 0, @Now);
END;

/* ---------- 3. Add Apartment: the pin picker (after the existing fields of this section) ---------- */
IF NOT EXISTS (SELECT 1 FROM dbo.PageField WHERE PageSectionId = @AddApartment AND EntityFieldName = 'Position' AND IsDeleted = 0)
  INSERT dbo.PageField (PageSectionId, FieldName, FieldType, EntityFieldName, DisplayOrder, IsRequired, IsVisible, IsReadOnly, Row, Width, IsActive, IsDeleted, CreatedAt)
  SELECT @AddApartment, N'Pin the apartment''s location', 63, 'Position', ISNULL(MAX(DisplayOrder), 0) + 1, 0, 1, 0, ISNULL(MAX(Row), 0) + 1, 12, 1, 0, @Now
  FROM dbo.PageField WHERE PageSectionId = @AddApartment AND IsDeleted = 0;

/* ---------- 4. Available Apartments map (read only; pins from each row's latitude / longitude) ---------- */
IF NOT EXISTS (SELECT 1 FROM dbo.PageField WHERE PageSectionId = @Available AND FieldType = 63 AND IsDeleted = 0)
BEGIN
  UPDATE dbo.PageField SET DisplayOrder = DisplayOrder + 1, ModifiedAt = @Now WHERE PageSectionId = @Available AND IsDeleted = 0;
  INSERT dbo.PageField (PageSectionId, FieldName, FieldType, EntityFieldName, DisplayOrder, IsRequired, IsVisible, IsReadOnly, Row, Width, IsActive, IsDeleted, CreatedAt)
  VALUES (@Available, 'Map', 63, 'Map', 0, 0, 1, 1, 0, 12, 1, 0, @Now);
END;

COMMIT;

SELECT 'location page' AS What, Id FROM dbo.FeaturePage WHERE ProductFeatureId = @FeatureId AND Slug = 'location' AND IsDeleted = 0;

/* ---------- Undo (run by hand) ----------
BEGIN TRAN;
DECLARE @P int = (SELECT p.Id FROM dbo.FeaturePage p JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId JOIN dbo.Product pr ON pr.Id = f.ProductId WHERE pr.Code = 'KONNET' AND p.Slug = 'location' AND p.IsDeleted = 0);
UPDATE dbo.PageField SET IsDeleted = 1 WHERE EntityFieldName = 'ShareLocation' AND FieldType = 60;
DELETE dbo.ProductRoleAccess WHERE FeaturePageId = @P;
UPDATE dbo.PageField SET IsDeleted = 1 WHERE PageSectionId IN (SELECT Id FROM dbo.PageSection WHERE FeaturePageId = @P);
UPDATE dbo.PageSection SET IsDeleted = 1 WHERE FeaturePageId = @P;
UPDATE dbo.FeaturePage SET IsDeleted = 1 WHERE Id = @P;
DECLARE @A int = (SELECT p.Id FROM dbo.FeaturePage p JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId JOIN dbo.Product pr ON pr.Id = f.ProductId WHERE pr.Code = 'KONNET' AND p.Slug = 'field-partners' AND p.IsDeleted = 0);
UPDATE dbo.PageField SET IsDeleted = 1 WHERE PageSectionId IN (SELECT Id FROM dbo.PageSection WHERE FeaturePageId = @A AND PageTitle = 'Live location');
UPDATE dbo.PageSection SET IsDeleted = 1 WHERE FeaturePageId = @A AND PageTitle = 'Live location';
UPDATE dbo.PageSection SET DisplayOrder = DisplayOrder - 1 WHERE FeaturePageId = @A AND IsDeleted = 0;
UPDATE fd SET fd.IsDeleted = 1 FROM dbo.PageField fd JOIN dbo.PageSection s ON s.Id = fd.PageSectionId JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId
WHERE fd.FieldType = 63 AND ((p.Slug = 'apartments/add' AND fd.EntityFieldName = 'Position') OR (p.Slug = 'promote' AND fd.EntityFieldName = 'Map'));
UPDATE fd SET fd.DisplayOrder = fd.DisplayOrder - 1 FROM dbo.PageField fd JOIN dbo.PageSection s ON s.Id = fd.PageSectionId JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId
WHERE p.Slug = 'promote' AND s.PageTitle = 'Available apartments' AND fd.IsDeleted = 0;
COMMIT;
*/

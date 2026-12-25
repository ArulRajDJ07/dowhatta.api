/* Konnet draft metadata (PlatformDB): the deck's maps for the Field Partner. Data only, no schema change, nothing
   published. Idempotent, one transaction, with an undo block at the end. Needs the web's Map field (field type 63) and
   its pins from the rows' latitude / longitude, which the web already draws.

   1. My Tasks: a map of the listed tasks' places above the list (a Map field in section "Tasks" of page "tasks").
   2. Page "map" (feature of "tasks"): one map of all of the partner's tasks, loaded from /api/product/partnertask/mine.
   3. FieldPartner may open it, and Map joins the bottom bar between Tasks and Profile.
   A task with no latitude / longitude simply has no pin. Apartments have no position yet (needs a migration, later PR). */
SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;

DECLARE @ProductId int = (SELECT Id FROM dbo.Product WHERE Code = 'KONNET' AND IsDeleted = 0);
IF @ProductId IS NULL THROW 50001, 'No live product with code KONNET', 1;
DECLARE @Now datetimeoffset = SYSDATETIMEOFFSET();
DECLARE @TasksPage int, @FeatureId int, @TasksSection int, @Template int;
SELECT TOP 1 @TasksPage = p.Id, @FeatureId = f.Id, @TasksSection = s.Id, @Template = s.LayoutTemplate
FROM dbo.PageSection s JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId
WHERE f.ProductId = @ProductId AND p.Slug = 'tasks' AND s.PageTitle = 'Tasks' AND s.IsDeleted = 0 AND p.IsDeleted = 0 AND f.IsDeleted = 0 ORDER BY s.Id;
IF @TasksSection IS NULL THROW 50002, 'The My Tasks section is missing', 1;
DECLARE @FieldPartnerRole int = (SELECT Id FROM dbo.ProductRole WHERE ProductId = @ProductId AND RoleKey = 'FieldPartner' AND IsDeleted = 0);
IF @FieldPartnerRole IS NULL THROW 50004, 'Role FieldPartner not found', 1;

BEGIN TRAN;

/* ---------- 1. My Tasks map (first field, so the pins sit above the rows; the other fields title the pins) ---------- */
IF NOT EXISTS (SELECT 1 FROM dbo.PageField WHERE PageSectionId = @TasksSection AND FieldType = 63 AND IsDeleted = 0)
BEGIN
  UPDATE dbo.PageField SET DisplayOrder = DisplayOrder + 1, ModifiedAt = @Now WHERE PageSectionId = @TasksSection AND IsDeleted = 0;
  INSERT dbo.PageField (PageSectionId, FieldName, FieldType, EntityFieldName, DisplayOrder, IsRequired, IsVisible, IsReadOnly, Row, Width, IsActive, IsDeleted, CreatedAt)
  VALUES (@TasksSection, 'Map', 63, 'Map', 0, 0, 1, 1, 0, 12, 1, 0, @Now);
END;

/* ---------- 2. Map page ---------- */
IF NOT EXISTS (SELECT 1 FROM dbo.FeaturePage WHERE ProductFeatureId = @FeatureId AND Slug = 'map' AND IsDeleted = 0)
  INSERT dbo.FeaturePage (ProductFeatureId, Slug, PageTitle, Description, EntityName, DisplayOrder, IsVisible, IsPublic, ShowInMenu,
                          RequiresApproval, IsEditableInStage, IsActive, IsDeleted, CreatedAt)
  VALUES (@FeatureId, 'map', 'Map', 'Where the partner''s tasks are', 'PartnerTask', 30, 1, 0, 0, 0, 0, 1, 0, @Now);
DECLARE @MapPage int = (SELECT Id FROM dbo.FeaturePage WHERE ProductFeatureId = @FeatureId AND Slug = 'map' AND IsDeleted = 0);

IF NOT EXISTS (SELECT 1 FROM dbo.PageSection WHERE FeaturePageId = @MapPage AND PageTitle = 'Task map' AND IsDeleted = 0)
  INSERT dbo.PageSection (FeaturePageId, PageTitle, Description, EntityName, DisplayOrder, LayoutTemplate, IsVisible, IsPublic, IsActive, IsDeleted, CreatedAt, WorkflowJson)
  VALUES (@MapPage, 'Task map', 'My tasks on a map', 'PartnerTask', 1, @Template, 1, 0, 1, 0, @Now,
          N'{"events":{"OnLoad":[{"action":"callApi","url":"/api/product/partnertask/mine","httpMethod":"GET","bindAs":"list"}]}}');
DECLARE @MapSection int = (SELECT Id FROM dbo.PageSection WHERE FeaturePageId = @MapPage AND PageTitle = 'Task map' AND IsDeleted = 0);

IF NOT EXISTS (SELECT 1 FROM dbo.PageField WHERE PageSectionId = @MapSection AND FieldType = 63 AND IsDeleted = 0)
  INSERT dbo.PageField (PageSectionId, FieldName, FieldType, EntityFieldName, DisplayOrder, IsRequired, IsVisible, IsReadOnly, Row, Width, IsActive, IsDeleted, CreatedAt)
  VALUES (@MapSection, 'Map', 63, 'Map', 1, 0, 1, 1, 1, 12, 1, 0, @Now);

/* ---------- 3. Access and bottom bar ---------- */
IF NOT EXISTS (SELECT 1 FROM dbo.ProductRoleAccess WHERE ProductRoleId = @FieldPartnerRole AND ProductFeatureId = @FeatureId
               AND (FeaturePageId IS NULL OR FeaturePageId = 0 OR FeaturePageId = @MapPage))
  INSERT dbo.ProductRoleAccess (ProductRoleId, ProductFeatureId, FeaturePageId, CanEdit, CreatedAt)
  VALUES (@FieldPartnerRole, @FeatureId, @MapPage, 0, @Now);

DECLARE @Group int = (SELECT TOP 1 ParentId FROM dbo.ProductNavigation WHERE ProductId = @ProductId AND Route = 'home/field-partner' AND IsDeleted = 0);
IF @Group IS NULL THROW 50005, 'Field Partner menu (Home item) not found', 1;
IF NOT EXISTS (SELECT 1 FROM dbo.ProductNavigation WHERE ProductId = @ProductId AND ParentId = @Group AND Route = 'map' AND IsDeleted = 0)
  INSERT dbo.ProductNavigation (ProductId, Platform, ParentId, NavigationType, NavigationGroup, Name, Icon, Route, DisplayOrder, IsVisible, IsActive,
                                ProductFeatureId, FeaturePageId, CreatedAt, IsDeleted)
  SELECT @ProductId, h.Platform, @Group, h.NavigationType, h.NavigationGroup, N'Map', N'map', 'map', 8, 1, 1, @FeatureId, @MapPage, @Now, 0
  FROM dbo.ProductNavigation h WHERE h.ProductId = @ProductId AND h.ParentId = @Group AND h.Route = 'home/field-partner' AND h.IsDeleted = 0;

COMMIT;

SELECT n.DisplayOrder, n.Name, n.Route, n.IsVisible FROM dbo.ProductNavigation n
WHERE n.ProductId = @ProductId AND n.ParentId = @Group AND n.IsDeleted = 0 ORDER BY n.IsVisible DESC, n.DisplayOrder;

/* ---------- Undo (run by hand) ----------
BEGIN TRAN;
DECLARE @P int = (SELECT p.Id FROM dbo.FeaturePage p JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId JOIN dbo.Product pr ON pr.Id = f.ProductId
                  WHERE pr.Code = 'KONNET' AND p.Slug = 'map' AND p.IsDeleted = 0);
UPDATE dbo.ProductNavigation SET IsDeleted = 1 WHERE FeaturePageId = @P AND Route = 'map';
DELETE dbo.ProductRoleAccess WHERE FeaturePageId = @P;
UPDATE dbo.PageField SET IsDeleted = 1 WHERE PageSectionId IN (SELECT Id FROM dbo.PageSection WHERE FeaturePageId = @P);
UPDATE dbo.PageSection SET IsDeleted = 1 WHERE FeaturePageId = @P;
UPDATE dbo.FeaturePage SET IsDeleted = 1 WHERE Id = @P;
DECLARE @S int = (SELECT TOP 1 s.Id FROM dbo.PageSection s JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId JOIN dbo.Product pr ON pr.Id = f.ProductId
                  WHERE pr.Code = 'KONNET' AND p.Slug = 'tasks' AND s.PageTitle = 'Tasks' AND s.IsDeleted = 0 AND p.IsDeleted = 0 ORDER BY s.Id);
UPDATE dbo.PageField SET IsDeleted = 1 WHERE PageSectionId = @S AND FieldType = 63 AND EntityFieldName = 'Map';
UPDATE dbo.PageField SET DisplayOrder = DisplayOrder - 1 WHERE PageSectionId = @S AND IsDeleted = 0;
COMMIT;
*/

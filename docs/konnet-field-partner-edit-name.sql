/* Konnet draft metadata (PlatformDB): the Field Partner can change their name. Data only, nothing published, NOT RUN. Idempotent, one transaction, undo at the end.
   Why: the Field Partner's "Profile" page is read only (FullName is a label, access is view). The API already saves it: PATCH api/product/fieldpartner/me
   changes only the fields sent (e.g. {"fullName":"..."}). So: a small page "profile/edit" (one field, "Your name"), loaded from GET fieldpartner/me
   (its "partner" object) and saved with PATCH, open to FieldPartner with edit, and an "Edit my name" entry under ACCOUNT on Mobile (after "Profile").
   Run after konnet-role-menus.sql (it needs the ACCOUNT category). Publish afterwards. */
SET XACT_ABORT ON;
SET NOCOUNT ON;
DECLARE @Now datetimeoffset = SYSDATETIMEOFFSET();
DECLARE @ProductId int = (SELECT Id FROM dbo.Product WHERE Code = 'KONNET' AND IsDeleted = 0);
IF @ProductId IS NULL THROW 50001, 'No live product with code KONNET', 1;
DECLARE @Feature int = (SELECT Id FROM dbo.ProductFeature WHERE ProductId = @ProductId AND FeatureCode = 'partner-home' AND IsDeleted = 0);
DECLARE @Role int = (SELECT TOP 1 Id FROM dbo.ProductRole WHERE ProductId = @ProductId AND RoleKey = 'FieldPartner' AND IsDeleted = 0 ORDER BY Id);
DECLARE @Account int = (SELECT TOP 1 Id FROM dbo.ProductNavigation WHERE ProductId = @ProductId AND Platform = 3 AND NavigationType = 1 AND Name = N'ACCOUNT' AND IsDeleted = 0 ORDER BY Id);
IF @Feature IS NULL OR @Role IS NULL OR @Account IS NULL THROW 50002, 'partner-home, role FieldPartner or the ACCOUNT category is missing (run konnet-role-menus.sql first)', 1;

BEGIN TRAN;
IF NOT EXISTS (SELECT 1 FROM dbo.FeaturePage WHERE ProductFeatureId = @Feature AND Slug = 'profile/edit' AND IsDeleted = 0)
  INSERT dbo.FeaturePage (ProductFeatureId, Slug, PageTitle, Description, EntityName, DisplayOrder, IsVisible, IsPublic, ShowInMenu, RequiresApproval,
                          IsEditableInStage, IsActive, IsDeleted, CreatedAt, SaveConfigJson, WorkflowJson)
  VALUES (@Feature, 'profile/edit', N'Edit my name', N'The name shown in the menu and to Admin', 'FieldPartner', 21, 1, 0, 0, 0, 0, 1, 0, @Now,
          N'{"mode":"internal","url":"/api/product/fieldpartner/me","method":"PATCH","httpMethod":"PATCH","payloadSource":"page","payloadMap":{"fullName":"FullName"},"successMessage":"Name saved"}',
          N'{"events":{"OnSave":[{"action":"validatePage"},{"action":"save"}]}}');
DECLARE @Page int = (SELECT Id FROM dbo.FeaturePage WHERE ProductFeatureId = @Feature AND Slug = 'profile/edit' AND IsDeleted = 0);
IF NOT EXISTS (SELECT 1 FROM dbo.PageSection WHERE FeaturePageId = @Page AND IsDeleted = 0)
  INSERT dbo.PageSection (FeaturePageId, PageTitle, EntityName, DisplayOrder, IsVisible, LayoutTemplate, IsPublic, IsActive, IsDeleted, CreatedAt, WorkflowJson)
  VALUES (@Page, N'Your name', 'FieldPartner', 1, 1, 0, 0, 1, 0, @Now,
          N'{"events":{"OnLoad":[{"action":"callApi","url":"/api/product/fieldpartner/me","httpMethod":"GET","resultPath":"partner","bindAs":"object"}]}}');
DECLARE @Section int = (SELECT TOP 1 Id FROM dbo.PageSection WHERE FeaturePageId = @Page AND IsDeleted = 0 ORDER BY Id);
IF NOT EXISTS (SELECT 1 FROM dbo.PageField WHERE PageSectionId = @Section AND EntityFieldName = 'FullName' AND IsDeleted = 0)
  INSERT dbo.PageField (PageSectionId, FieldName, FieldType, Placeholder, EntityFieldName, DisplayOrder, IsRequired, IsVisible, IsReadOnly, Row, Width, IsActive, IsDeleted, CreatedAt)
  VALUES (@Section, N'Your name', 1, N'How should we show you?', 'FullName', 1, 1, 1, 0, 1, 12, 1, 0, @Now);
IF NOT EXISTS (SELECT 1 FROM dbo.ProductRoleAccess WHERE ProductRoleId = @Role AND ProductFeatureId = @Feature AND FeaturePageId = @Page)
  INSERT dbo.ProductRoleAccess (ProductRoleId, ProductFeatureId, FeaturePageId, CanEdit, CreatedAt) VALUES (@Role, @Feature, @Page, 1, @Now);
IF NOT EXISTS (SELECT 1 FROM dbo.ProductNavigation WHERE ProductId = @ProductId AND Platform = 3 AND Route = 'profile/edit' AND IsDeleted = 0)
  INSERT dbo.ProductNavigation (ProductId, Platform, ParentId, NavigationType, NavigationGroup, Name, Icon, Route, DisplayOrder, IsVisible, IsActive,
                                ProductFeatureId, FeaturePageId, IsDeleted, CreatedAt)
  SELECT @ProductId, 3, @Account, 2, c.NavigationGroup, N'Edit my name', N'user-edit', 'profile/edit', 2, 1, 1, @Feature, @Page, 0, @Now
  FROM dbo.ProductNavigation c WHERE c.Id = @Account;
COMMIT;
GO

/* ---------- Undo (run by hand; switches off, deletes only the role access row this script added) ----------
   ProductRoleAccess has no IsDeleted column. If its row is left pointing at the switched-off page, publish stops with ROLE_PAGE_INVALID.
UPDATE dbo.ProductNavigation SET IsDeleted = 1 WHERE Route = 'profile/edit' AND Platform = 3;
UPDATE dbo.FeaturePage SET IsDeleted = 1 WHERE Slug = 'profile/edit';
DELETE a FROM dbo.ProductRoleAccess a JOIN dbo.FeaturePage p ON p.Id = a.FeaturePageId WHERE p.Slug = 'profile/edit' AND p.IsDeleted = 1;
*/

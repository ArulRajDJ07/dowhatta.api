/* Konnet draft metadata (PlatformDB): one menu per role in shared categories, an Admin who can add apartments, and one "My profile" page per role
   with a saved name (Admin: name and photo on the same page).
   Data only, no schema change, nothing published (publish is the step after this script). One transaction, idempotent, undo block at the end.
   NOT RUN. Written against the live read-only check of 2026-12-28 (konnet/menus-by-role/menus-precheck-result.md: snapshot 3 active).

   What the check showed, and so what this script does NOT do:
   - konnet-menus-by-role.sql is already in effect: Admin holds whole-feature rows only for admin-dashboard, apartment-management and
     field-partners, plus page rows for forecast, bookings/{id}, promote/requests(+{id}), tasks/{id}, tasks/add. So no Admin access is removed.
   - Admin already may open and edit apartments/add (whole apartment-management feature, edit). It only lacks the button and a menu entry.

   1. "Add apartment" button at the top of Admin's Apartments page (admin/apartments): a section "Add" with a Button field (type 60) to apartments/add.
   2. My profile, one page per role. Admin: the existing admin/profile page gets a "Your name" field and now saves with PUT api/product/profile/me
      (name + photo together). Apartment Partner and Brand Partner: new page account/profile ("Your name" only, same endpoint). Nobody sees two.
      Needs the AddProfileDisplayName migration and the API PR (PUT profile/me) first.
   3. Categories, shared by all roles (Mobile): OVERVIEW, PEOPLE, APARTMENTS, WORK, PROMOTIONS, ACCOUNT. Each page has one menu row, moved into its
      category (ParentId and DisplayOrder updated); each role sees only the rows whose page it may open. The old role-named categories stay, empty
      (the web hides them). The Field Partner's My Apartments and Add Apartment rows were hidden (IsVisible 0); they are shown again so the Field
      Partner's menu lists them. A second row for a page already placed is switched off (IsVisible 0), none deleted.
   After the run: publish Konnet (POST api/studio/publishing/publish/{productId}); the org is pinned to a snapshot until the pin is moved. */
SET XACT_ABORT ON;
SET NOCOUNT ON;
DECLARE @Now datetimeoffset = SYSDATETIMEOFFSET();
DECLARE @ProductId int = (SELECT Id FROM dbo.Product WHERE Code = 'KONNET' AND IsDeleted = 0);
IF @ProductId IS NULL THROW 50001, 'No live product with code KONNET', 1;
DECLARE @AdminFeature int = (SELECT Id FROM dbo.ProductFeature WHERE ProductId = @ProductId AND FeatureCode = 'admin-dashboard' AND IsDeleted = 0);
DECLARE @HomeFeature int = (SELECT Id FROM dbo.ProductFeature WHERE ProductId = @ProductId AND FeatureCode = 'partner-home' AND IsDeleted = 0);
IF @AdminFeature IS NULL OR @HomeFeature IS NULL THROW 50003, 'Feature admin-dashboard or partner-home is missing', 1;
DECLARE @AptsPage int = (SELECT Id FROM dbo.FeaturePage WHERE ProductFeatureId = @AdminFeature AND Slug = 'admin/apartments' AND IsDeleted = 0);
DECLARE @AdminProfilePage int = (SELECT Id FROM dbo.FeaturePage WHERE ProductFeatureId = @AdminFeature AND Slug = 'admin/profile' AND IsDeleted = 0);
IF @AptsPage IS NULL OR @AdminProfilePage IS NULL THROW 50005, 'Page admin/apartments or admin/profile not found', 1;
IF NOT EXISTS (SELECT 1 FROM dbo.FeaturePage p JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId WHERE f.ProductId = @ProductId AND p.Slug = 'apartments/add' AND p.IsDeleted = 0)
  THROW 50006, 'Page apartments/add not found', 1;

BEGIN TRAN;

/* 1. "Add apartment" button on Admin's Apartments page. */
IF NOT EXISTS (SELECT 1 FROM dbo.PageSection WHERE FeaturePageId = @AptsPage AND PageTitle = N'Add' AND IsDeleted = 0)
  INSERT dbo.PageSection (FeaturePageId, PageTitle, EntityName, DisplayOrder, IsVisible, LayoutTemplate, IsPublic, IsActive, IsDeleted, CreatedAt)
  SELECT @AptsPage, N'Add', EntityName, 0, 1, 0, 0, 1, 0, @Now FROM dbo.FeaturePage WHERE Id = @AptsPage;
DECLARE @AddSection int = (SELECT TOP 1 Id FROM dbo.PageSection WHERE FeaturePageId = @AptsPage AND PageTitle = N'Add' AND IsDeleted = 0 ORDER BY Id);
IF NOT EXISTS (SELECT 1 FROM dbo.PageField WHERE PageSectionId = @AddSection AND EntityFieldName = 'AddApartment' AND IsDeleted = 0)
  INSERT dbo.PageField (PageSectionId, FieldName, FieldType, EntityFieldName, Value, DisplayOrder, IsRequired, IsVisible, IsReadOnly, Row, Width, IsActive, IsDeleted, CreatedAt)
  VALUES (@AddSection, N'Add apartment', 60, 'AddApartment', N'apartments/add', 1, 0, 1, 1, 1, 12, 1, 0, @Now);

/* 2a. Admin: name field on the existing profile page, saved together with the photo. */
DECLARE @PhotoSection int = (SELECT TOP 1 Id FROM dbo.PageSection WHERE FeaturePageId = @AdminProfilePage AND IsDeleted = 0 ORDER BY DisplayOrder, Id);
IF @PhotoSection IS NULL THROW 50007, 'admin/profile has no section', 1;
IF NOT EXISTS (SELECT 1 FROM dbo.PageField WHERE PageSectionId = @PhotoSection AND EntityFieldName = 'DisplayName' AND IsDeleted = 0)
  INSERT dbo.PageField (PageSectionId, FieldName, FieldType, Placeholder, EntityFieldName, DisplayOrder, IsRequired, IsVisible, IsReadOnly, Row, Width, IsActive, IsDeleted, CreatedAt)
  VALUES (@PhotoSection, N'Your name', 1, N'How should we show you?', 'DisplayName', 0, 0, 1, 0, 0, 12, 1, 0, @Now);
UPDATE dbo.FeaturePage SET ModifiedAt = @Now,
  SaveConfigJson = N'{"mode":"internal","url":"/api/product/profile/me","method":"PUT","httpMethod":"PUT","payloadSource":"page","payloadMap":{"displayName":"DisplayName","photoFileId":"PhotoFileId"},"successMessage":"Profile saved"}'
WHERE Id = @AdminProfilePage AND ISNULL(SaveConfigJson, N'') LIKE N'%/profile/me/photo%';

/* 2b. Apartment Partner and Brand Partner: new page account/profile (name only). */
IF NOT EXISTS (SELECT 1 FROM dbo.FeaturePage WHERE ProductFeatureId = @HomeFeature AND Slug = 'account/profile' AND IsDeleted = 0)
  INSERT dbo.FeaturePage (ProductFeatureId, Slug, PageTitle, Description, EntityName, DisplayOrder, IsVisible, IsPublic, ShowInMenu, RequiresApproval,
                          IsEditableInStage, IsActive, IsDeleted, CreatedAt, SaveConfigJson, WorkflowJson)
  VALUES (@HomeFeature, 'account/profile', N'My profile', N'The name shown in the menu', 'UserDetail', 30, 1, 0, 0, 0, 0, 1, 0, @Now,
          N'{"mode":"internal","url":"/api/product/profile/me","method":"PUT","httpMethod":"PUT","payloadSource":"page","payloadMap":{"displayName":"DisplayName"},"successMessage":"Profile saved"}',
          N'{"events":{"OnSave":[{"action":"validatePage"},{"action":"save"}]}}');
DECLARE @ProfilePage int = (SELECT Id FROM dbo.FeaturePage WHERE ProductFeatureId = @HomeFeature AND Slug = 'account/profile' AND IsDeleted = 0);
IF NOT EXISTS (SELECT 1 FROM dbo.PageSection WHERE FeaturePageId = @ProfilePage AND IsDeleted = 0)
  INSERT dbo.PageSection (FeaturePageId, PageTitle, EntityName, DisplayOrder, IsVisible, LayoutTemplate, IsPublic, IsActive, IsDeleted, CreatedAt, WorkflowJson)
  VALUES (@ProfilePage, N'Your name', 'UserDetail', 1, 1, 0, 0, 1, 0, @Now,
          N'{"events":{"OnLoad":[{"action":"callApi","url":"/api/product/profile/me","httpMethod":"GET","bindAs":"object"}]}}');
DECLARE @ProfileSection int = (SELECT TOP 1 Id FROM dbo.PageSection WHERE FeaturePageId = @ProfilePage AND IsDeleted = 0 ORDER BY Id);
IF NOT EXISTS (SELECT 1 FROM dbo.PageField WHERE PageSectionId = @ProfileSection AND EntityFieldName = 'DisplayName' AND IsDeleted = 0)
  INSERT dbo.PageField (PageSectionId, FieldName, FieldType, Placeholder, EntityFieldName, DisplayOrder, IsRequired, IsVisible, IsReadOnly, Row, Width, IsActive, IsDeleted, CreatedAt)
  VALUES (@ProfileSection, N'Your name', 1, N'How should we show you?', 'DisplayName', 1, 0, 1, 0, 1, 12, 1, 0, @Now);
INSERT dbo.ProductRoleAccess (ProductRoleId, ProductFeatureId, FeaturePageId, CanEdit, CreatedAt)
SELECT r.Id, @HomeFeature, @ProfilePage, 1, @Now
FROM dbo.ProductRole r
WHERE r.ProductId = @ProductId AND r.IsDeleted = 0 AND r.RoleKey IN ('ApartmentPartner', 'BrandPartner')
  AND NOT EXISTS (SELECT 1 FROM dbo.ProductRoleAccess x WHERE x.ProductRoleId = r.Id AND x.ProductFeatureId = @HomeFeature AND x.FeaturePageId = @ProfilePage);
IF NOT EXISTS (SELECT 1 FROM dbo.ProductNavigation WHERE ProductId = @ProductId AND Platform = 3 AND Route = 'account/profile' AND IsDeleted = 0)
  INSERT dbo.ProductNavigation (ProductId, Platform, ParentId, NavigationType, NavigationGroup, Name, Icon, Route, DisplayOrder, IsVisible, IsActive,
                                ProductFeatureId, FeaturePageId, IsDeleted, CreatedAt)
  SELECT TOP 1 @ProductId, 3, NULL, 2, c.NavigationGroup, N'My profile', N'user', 'account/profile', 0, 1, 1, @HomeFeature, @ProfilePage, 0, @Now
  FROM dbo.ProductNavigation c WHERE c.ProductId = @ProductId AND c.Platform = 3 AND c.NavigationType = 1 AND c.IsDeleted = 0 ORDER BY c.Id;

/* 3. Categories (Mobile = 3). */
DECLARE @Cats TABLE (Name nvarchar(256), Icon nvarchar(100), Ord int);
INSERT @Cats VALUES (N'OVERVIEW', N'home', 10), (N'PEOPLE', N'users', 20), (N'APARTMENTS', N'building', 30), (N'WORK', N'tasks', 40), (N'PROMOTIONS', N'bullhorn', 50), (N'ACCOUNT', N'user', 90);
INSERT dbo.ProductNavigation (ProductId, Platform, ParentId, NavigationType, NavigationGroup, Name, Icon, Route, DisplayOrder, IsVisible, IsActive, IsDeleted, CreatedAt)
SELECT @ProductId, 3, NULL, 1, (SELECT TOP 1 NavigationGroup FROM dbo.ProductNavigation WHERE ProductId = @ProductId AND Platform = 3 AND NavigationType = 1 AND IsDeleted = 0 ORDER BY Id),
       c.Name, c.Icon, NULL, c.Ord, 1, 1, 0, @Now
FROM @Cats c
WHERE NOT EXISTS (SELECT 1 FROM dbo.ProductNavigation x WHERE x.ProductId = @ProductId AND x.Platform = 3 AND x.NavigationType = 1 AND x.Name = c.Name AND x.IsDeleted = 0);

DECLARE @Place TABLE (Route nvarchar(256), Category nvarchar(256), Ord int);
INSERT @Place VALUES
 ('home/field-partner', 'OVERVIEW', 1), ('home/apartment-partner', 'OVERVIEW', 2), ('admin/dashboard', 'OVERVIEW', 3), ('brand/dashboard', 'OVERVIEW', 4), ('availability/forecast', 'OVERVIEW', 5),
 ('field-partners', 'PEOPLE', 1), ('admin/approvals', 'PEOPLE', 2),
 ('admin/apartments', 'APARTMENTS', 1), ('apartments', 'APARTMENTS', 2), ('apartments/add', 'APARTMENTS', 3), ('availability', 'APARTMENTS', 4), ('availability/bookings', 'APARTMENTS', 5),
 ('tasks', 'WORK', 1), ('map', 'WORK', 2), ('admin/tasks', 'WORK', 3), ('admin/bookings', 'WORK', 4),
 ('promote/choose', 'PROMOTIONS', 1), ('promote/post', 'PROMOTIONS', 2), ('promote/requests', 'PROMOTIONS', 3),
 ('profile', 'ACCOUNT', 1), ('admin/profile', 'ACCOUNT', 2), ('account/profile', 'ACCOUNT', 3);

/* The Field Partner's My Apartments and Add Apartment were hidden from the menu: shown again. */
UPDATE dbo.ProductNavigation SET IsVisible = 1, ModifiedAt = @Now
WHERE ProductId = @ProductId AND Platform = 3 AND NavigationType = 2 AND IsDeleted = 0 AND IsVisible = 0 AND Route IN ('apartments', 'apartments/add');
/* one row per page: any later row of the same route is switched off */
UPDATE n SET n.IsVisible = 0, n.ModifiedAt = @Now
FROM dbo.ProductNavigation n JOIN @Place p ON p.Route = n.Route
WHERE n.ProductId = @ProductId AND n.Platform = 3 AND n.NavigationType = 2 AND n.IsDeleted = 0 AND n.IsVisible = 1
  AND n.Id > (SELECT MIN(m.Id) FROM dbo.ProductNavigation m WHERE m.ProductId = @ProductId AND m.Platform = 3 AND m.NavigationType = 2 AND m.IsDeleted = 0 AND m.IsVisible = 1 AND m.Route = n.Route);
UPDATE n SET n.ParentId = c.Id, n.DisplayOrder = p.Ord, n.ModifiedAt = @Now
FROM dbo.ProductNavigation n
JOIN @Place p ON p.Route = n.Route
JOIN dbo.ProductNavigation c ON c.ProductId = @ProductId AND c.Platform = 3 AND c.NavigationType = 1 AND c.Name = p.Category AND c.IsDeleted = 0
WHERE n.ProductId = @ProductId AND n.Platform = 3 AND n.NavigationType = 2 AND n.IsDeleted = 0 AND n.IsVisible = 1
  AND (ISNULL(n.ParentId, 0) <> c.Id OR n.DisplayOrder <> p.Ord);

COMMIT;

/* AFTER */
SELECT g.DisplayOrder AS CatOrder, g.Name AS [Category], n.DisplayOrder, n.Name, n.Route, n.IsVisible
FROM dbo.ProductNavigation n JOIN dbo.ProductNavigation g ON g.Id = n.ParentId
WHERE n.ProductId = @ProductId AND n.Platform = 3 AND n.NavigationType = 2 AND n.IsDeleted = 0 ORDER BY g.DisplayOrder, n.DisplayOrder;
GO

/* ---------- Undo (run by hand; nothing was deleted, so everything is put back) ----------
SET XACT_ABORT ON;
DECLARE @ProductId int = (SELECT Id FROM dbo.Product WHERE Code = 'KONNET' AND IsDeleted = 0);
BEGIN TRAN;
-- Mobile menu rows as they were before (Id, ParentId, DisplayOrder, IsVisible) from the check of 2026-12-28:
UPDATE n SET n.ParentId = o.ParentId, n.DisplayOrder = o.Ord, n.IsVisible = o.Vis
FROM dbo.ProductNavigation n JOIN (VALUES
   (18,5,0,1),
   (6,5,1,1),
   (7,5,2,0),
   (8,5,3,0),
   (28,5,8,1),
   (21,5,9,1),
   (17,9,0,1),
   (10,9,1,1),
   (11,9,2,1),
   (30,9,3,1),
   (13,12,1,1),
   (14,12,2,1),
   (15,12,3,1),
   (16,12,4,1),
   (20,19,1,1),
   (24,19,2,1),
   (25,19,3,1),
   (26,19,4,1),
   (27,19,5,1),
   (32,19,6,1),
   (34,19,20,1)
) o(Id, ParentId, Ord, Vis) ON o.Id = n.Id;
-- The six categories this script created, the new page and its menu row, the button, the name field:
UPDATE dbo.ProductNavigation SET IsDeleted = 1 WHERE ProductId = @ProductId AND Platform = 3
  AND ((NavigationType = 1 AND Name IN (N'OVERVIEW', N'PEOPLE', N'APARTMENTS', N'WORK', N'PROMOTIONS', N'ACCOUNT') AND CreatedAt >= '2026-12-28') OR Route = 'account/profile');
UPDATE dbo.FeaturePage SET IsDeleted = 1 WHERE Slug = 'account/profile';
UPDATE f SET f.IsDeleted = 1 FROM dbo.PageField f JOIN dbo.PageSection s ON s.Id = f.PageSectionId JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId
  WHERE (f.EntityFieldName = 'AddApartment' AND p.Slug = 'admin/apartments') OR (f.EntityFieldName = 'DisplayName' AND p.Slug IN ('admin/profile', 'account/profile'));
UPDATE dbo.PageSection SET IsDeleted = 1 WHERE PageTitle = N'Add' AND FeaturePageId IN (SELECT Id FROM dbo.FeaturePage WHERE Slug = 'admin/apartments');
UPDATE dbo.FeaturePage SET SaveConfigJson = N'{"mode":"internal","url":"/api/product/profile/me/photo","httpMethod":"PUT","payloadSource":"page","payloadMap":{"photoFileId":"PhotoFileId"},"successMessage":"Photo saved"}'
  WHERE Slug = 'admin/profile';
COMMIT;
*/

/* Konnet draft metadata (PlatformDB): one menu per role, an Admin who can add apartments, and "My profile" with a saved name.
   Data only, no schema change, nothing published (publish is step 3 below). One transaction, idempotent, undo block at the end.
   NOT RUN. Run 00-menus-precheck.select.sql (konnet/menus-by-role) first and check its output against the assumptions below.
   Supersedes the access part of konnet-menus-by-role.sql (do not run both); that script's Map-rows part (3) stays separate.

   1. Admin keeps every page it uses and stops holding whole partner/brand features, so its menu no longer lists My Tasks, Map,
      Listings, Brand Dashboard, Promote, Create Post and so on. What Admin LOSES (can no longer open as a screen; the API still
      decides what data Admin may read): My Tasks, Task Map, Enable Listings, Available Bookings, Brand Dashboard, Promote, Create Post,
      Booking Details, My Apartments (Admin has its own Apartments page). What Admin KEEPS: admin-dashboard, field-partners and
      apartment-management whole; availability/forecast, availability/bookings/{id}, promote/requests(+{id}), tasks/add, tasks/{id};
      and NEW as editable: apartments/add and apartments/{id}/edit.
      The only rows removed are Admin's whole-feature permission rows for availability, brand-promotion, partner-tasks, brand-partner and
      apartment-listings (after the page rows that replace them are added). No data row, page or menu is deleted. Undo restores them.
   2. Admin can add apartments: an "Add apartment" button at the top of Admin's Apartments page (admin/apartments) and the shared
      "Add apartment" menu entry (APARTMENTS, step 4; Admin may open the page now), both opening apartments/add, the Field Partner's form. The API already lets an Admin
      save it; the apartment is not linked to a Field Partner (FieldPartnerID stays 0), the owner's number is its contact number.
   3. "My profile" for Admin, Apartment Partner and Brand Partner: page account/profile (one field, "Your name", loaded from
      GET api/product/profile/me and saved with PUT api/product/profile/me/name) and a "My profile" entry in each role's category
      on Mobile, unless that category already has one. Needs the AddProfileDisplayName migration (docs/migrations) applied first.
   4. Categories, from metadata and shared by all roles: OVERVIEW, PEOPLE, APARTMENTS, WORK, PROMOTIONS, ACCOUNT (Mobile). Each page has ONE
      menu row, moved (ParentId, DisplayOrder updated) into its category; every role sees only the rows whose page it may open, so an
      Admin and a Field Partner share "Add apartment" and nobody sees a partner's section. The role-named categories (Admin, Field Partner,
      Apartment Partner, Brand Partner) are left in place, now empty (the web hides empty categories). A second menu row for a page already
      moved is switched off (IsVisible = 0), not deleted. Admin's old "My profile" (admin/profile, the photo) is renamed "Profile photo"
      so Admin has "My profile" (the name) once. Another product sets its own categories the same way.
   After the run: publish Konnet (POST api/studio/publishing/publish/{productId}), then move the org's pin if it is pinned.
   The web lists a page once, in the category named like the user's role (web PR), so no menu rows need removing for that. */
SET XACT_ABORT ON;
SET NOCOUNT ON;
DECLARE @Now datetimeoffset = SYSDATETIMEOFFSET();
DECLARE @ProductId int = (SELECT Id FROM dbo.Product WHERE Code = 'KONNET' AND IsDeleted = 0);
IF @ProductId IS NULL THROW 50001, 'No live product with code KONNET', 1;
DECLARE @Admin int = (SELECT TOP 1 Id FROM dbo.ProductRole WHERE ProductId = @ProductId AND RoleKey = 'Admin' AND IsDeleted = 0 ORDER BY Id);
IF @Admin IS NULL THROW 50002, 'Role Admin not found', 1;

DECLARE @Feature TABLE (Code nvarchar(100), Id int);
INSERT @Feature SELECT FeatureCode, Id FROM dbo.ProductFeature WHERE ProductId = @ProductId AND IsDeleted = 0
  AND FeatureCode IN ('availability', 'brand-promotion', 'partner-tasks', 'brand-partner', 'apartment-listings', 'partner-home', 'admin-dashboard');
IF (SELECT COUNT(*) FROM @Feature) <> 7 THROW 50003, 'A Konnet feature is missing (availability, brand-promotion, partner-tasks, brand-partner, apartment-listings, partner-home, admin-dashboard)', 1;

/* The pages Admin keeps (or gets) in those features. */
DECLARE @Keep TABLE (Code nvarchar(100), Slug nvarchar(200), CanEdit bit, PageId int);
INSERT @Keep (Code, Slug, CanEdit) VALUES
  ('availability', 'availability/forecast', 0), ('availability', 'availability/bookings/{id}', 0),
  ('brand-promotion', 'promote/requests', 0), ('brand-promotion', 'promote/requests/{id}', 0),
  ('partner-tasks', 'tasks/add', 1), ('partner-tasks', 'tasks/{id}', 1),
  ('apartment-listings', 'apartments/add', 1), ('apartment-listings', 'apartments/{id}/edit', 1);
UPDATE k SET k.PageId = p.Id FROM @Keep k JOIN @Feature f ON f.Code = k.Code
  JOIN dbo.FeaturePage p ON p.ProductFeatureId = f.Id AND p.Slug = k.Slug AND p.IsDeleted = 0;
IF EXISTS (SELECT 1 FROM @Keep WHERE PageId IS NULL)
  THROW 50004, 'A page Admin keeps is missing (run konnet-booking-views.sql, konnet-brand-approval-and-campaigns.sql and konnet/apartment-edit/01-apartment-edit.sql first)', 1;

DECLARE @AdminFeature int = (SELECT Id FROM @Feature WHERE Code = 'admin-dashboard');
DECLARE @AptsPage int = (SELECT Id FROM dbo.FeaturePage WHERE ProductFeatureId = @AdminFeature AND Slug = 'admin/apartments' AND IsDeleted = 0);
IF @AptsPage IS NULL THROW 50005, 'Page admin/apartments not found', 1;
DECLARE @AddAptPage int = (SELECT PageId FROM @Keep WHERE Slug = 'apartments/add');
DECLARE @AddAptFeature int = (SELECT Id FROM @Feature WHERE Code = 'apartment-listings');
DECLARE @HomeFeature int = (SELECT Id FROM @Feature WHERE Code = 'partner-home');

/* BEFORE (keep this output for the undo) */
SELECT 'before' AS [When], a.Id AS AccessId, f.Code, a.FeaturePageId, a.CanEdit FROM dbo.ProductRoleAccess a JOIN @Feature f ON f.Id = a.ProductFeatureId WHERE a.ProductRoleId = @Admin;

BEGIN TRAN;

/* 1. Admin: page rows first (view, or edit where listed), then drop the whole-feature rows of the five features. */
INSERT dbo.ProductRoleAccess (ProductRoleId, ProductFeatureId, FeaturePageId, CanEdit, CreatedAt)
SELECT @Admin, f.Id, k.PageId, k.CanEdit, @Now FROM @Keep k JOIN @Feature f ON f.Code = k.Code
WHERE NOT EXISTS (SELECT 1 FROM dbo.ProductRoleAccess a WHERE a.ProductRoleId = @Admin AND a.ProductFeatureId = f.Id AND a.FeaturePageId = k.PageId);
/* a page row that exists but is view-only becomes editable where this list says so */
UPDATE a SET a.CanEdit = 1, a.ModifiedAt = @Now FROM dbo.ProductRoleAccess a JOIN @Keep k ON k.PageId = a.FeaturePageId
WHERE a.ProductRoleId = @Admin AND k.CanEdit = 1 AND a.CanEdit = 0;
DELETE a FROM dbo.ProductRoleAccess a JOIN @Feature f ON f.Id = a.ProductFeatureId
WHERE a.ProductRoleId = @Admin AND (a.FeaturePageId IS NULL OR a.FeaturePageId = 0)
  AND f.Code IN ('availability', 'brand-promotion', 'partner-tasks', 'brand-partner', 'apartment-listings');

/* 2a. "Add apartment" button on Admin's Apartments page: its own section above the list, one Button field (type 60, Value = the route). */
IF NOT EXISTS (SELECT 1 FROM dbo.PageSection WHERE FeaturePageId = @AptsPage AND PageTitle = N'Add' AND IsDeleted = 0)
  INSERT dbo.PageSection (FeaturePageId, PageTitle, EntityName, DisplayOrder, IsVisible, LayoutTemplate, IsPublic, IsActive, IsDeleted, CreatedAt)
  SELECT @AptsPage, N'Add', EntityName, 0, 1, 0, 0, 1, 0, @Now FROM dbo.FeaturePage WHERE Id = @AptsPage;
DECLARE @AddSection int = (SELECT TOP 1 Id FROM dbo.PageSection WHERE FeaturePageId = @AptsPage AND PageTitle = N'Add' AND IsDeleted = 0 ORDER BY Id);
IF NOT EXISTS (SELECT 1 FROM dbo.PageField WHERE PageSectionId = @AddSection AND EntityFieldName = 'AddApartment' AND IsDeleted = 0)
  INSERT dbo.PageField (PageSectionId, FieldName, FieldType, EntityFieldName, Value, DisplayOrder, IsRequired, IsVisible, IsReadOnly, Row, Width, IsActive, IsDeleted, CreatedAt)
  VALUES (@AddSection, N'Add apartment', 60, 'AddApartment', N'apartments/add', 1, 0, 1, 1, 1, 12, 1, 0, @Now);

/* 3. My profile (saved name) for Admin, Apartment Partner, Brand Partner. */
IF NOT EXISTS (SELECT 1 FROM dbo.FeaturePage WHERE ProductFeatureId = @HomeFeature AND Slug = 'account/profile' AND IsDeleted = 0)
  INSERT dbo.FeaturePage (ProductFeatureId, Slug, PageTitle, Description, EntityName, DisplayOrder, IsVisible, IsPublic, ShowInMenu, RequiresApproval,
                          IsEditableInStage, IsActive, IsDeleted, CreatedAt, SaveConfigJson, WorkflowJson)
  VALUES (@HomeFeature, 'account/profile', N'My profile', N'The name shown in the menu', 'UserDetail', 30, 1, 0, 0, 0, 0, 1, 0, @Now,
          N'{"mode":"internal","url":"/api/product/profile/me/name","method":"PUT","httpMethod":"PUT","payloadSource":"page","successMessage":"Name saved"}',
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
WHERE r.ProductId = @ProductId AND r.IsDeleted = 0 AND r.RoleKey IN ('Admin', 'ApartmentPartner', 'BrandPartner')
  AND NOT EXISTS (SELECT 1 FROM dbo.ProductRoleAccess x WHERE x.ProductRoleId = r.Id AND x.ProductFeatureId = @HomeFeature AND x.FeaturePageId = @ProfilePage);

/* the new "My profile" row (Mobile); step 4 puts it into ACCOUNT */
IF NOT EXISTS (SELECT 1 FROM dbo.ProductNavigation WHERE ProductId = @ProductId AND Platform = 3 AND Route = 'account/profile' AND IsDeleted = 0)
  INSERT dbo.ProductNavigation (ProductId, Platform, ParentId, NavigationType, NavigationGroup, Name, Icon, Route, DisplayOrder, IsVisible, IsActive,
                                ProductFeatureId, FeaturePageId, IsDeleted, CreatedAt)
  SELECT TOP 1 @ProductId, 3, NULL, 2, c.NavigationGroup, N'My profile', N'user', 'account/profile', 0, 1, 1, @HomeFeature, @ProfilePage, 0, @Now
  FROM dbo.ProductNavigation c WHERE c.ProductId = @ProductId AND c.Platform = 3 AND c.NavigationType = 1 AND c.IsDeleted = 0 ORDER BY c.Id;

/* 4. Categories (Mobile = 3): create what is missing, then move each page's one menu row into its category. */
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
 ('promote', 'PROMOTIONS', 1), ('promote/post', 'PROMOTIONS', 2), ('promote/requests', 'PROMOTIONS', 3),
 ('profile', 'ACCOUNT', 1), ('admin/profile', 'ACCOUNT', 2), ('account/profile', 'ACCOUNT', 3);

/* one row per page: the lowest Id stays and moves; any other row of the same route is switched off */
UPDATE n SET n.IsVisible = 0, n.ModifiedAt = @Now
FROM dbo.ProductNavigation n JOIN @Place p ON p.Route = n.Route
WHERE n.ProductId = @ProductId AND n.Platform = 3 AND n.NavigationType = 2 AND n.IsDeleted = 0 AND n.IsVisible = 1
  AND n.Id > (SELECT MIN(m.Id) FROM dbo.ProductNavigation m WHERE m.ProductId = @ProductId AND m.Platform = 3 AND m.NavigationType = 2 AND m.IsDeleted = 0 AND m.Route = n.Route);
UPDATE n SET n.ParentId = c.Id, n.DisplayOrder = p.Ord, n.ModifiedAt = @Now
FROM dbo.ProductNavigation n
JOIN @Place p ON p.Route = n.Route
JOIN dbo.ProductNavigation c ON c.ProductId = @ProductId AND c.Platform = 3 AND c.NavigationType = 1 AND c.Name = p.Category AND c.IsDeleted = 0
WHERE n.ProductId = @ProductId AND n.Platform = 3 AND n.NavigationType = 2 AND n.IsDeleted = 0 AND n.IsVisible = 1
  AND (ISNULL(n.ParentId, 0) <> c.Id OR n.DisplayOrder <> p.Ord);
/* Admin has two profile rows: the photo one is renamed, so "My profile" is the name */
UPDATE dbo.ProductNavigation SET Name = N'Profile photo', ModifiedAt = @Now
WHERE ProductId = @ProductId AND Platform = 3 AND Route = 'admin/profile' AND Name = N'My profile' AND IsDeleted = 0;

COMMIT;

/* AFTER */
SELECT 'after' AS [When], f.Code, a.FeaturePageId, a.CanEdit FROM dbo.ProductRoleAccess a JOIN @Feature f ON f.Id = a.ProductFeatureId WHERE a.ProductRoleId = @Admin;
SELECT g.DisplayOrder AS CatOrder, g.Name AS [Category], n.DisplayOrder, n.Name, n.Route, n.IsVisible FROM dbo.ProductNavigation n JOIN dbo.ProductNavigation g ON g.Id = n.ParentId
WHERE n.ProductId = @ProductId AND n.Platform = 3 AND n.NavigationType = 2 AND n.IsDeleted = 0 ORDER BY g.DisplayOrder, n.DisplayOrder;
GO

/* ---------- Undo (run by hand) ----------
SET XACT_ABORT ON;
DECLARE @ProductId int = (SELECT Id FROM dbo.Product WHERE Code = 'KONNET' AND IsDeleted = 0);
DECLARE @Admin int = (SELECT TOP 1 Id FROM dbo.ProductRole WHERE ProductId = @ProductId AND RoleKey = 'Admin' AND IsDeleted = 0 ORDER BY Id);
BEGIN TRAN;
-- Admin: the whole features again. CanEdit as in the 'before' output (partner-tasks was edit, the others view; use the 'before' rows if they differ).
INSERT dbo.ProductRoleAccess (ProductRoleId, ProductFeatureId, FeaturePageId, CanEdit, CreatedAt)
SELECT @Admin, f.Id, NULL, CASE WHEN f.FeatureCode = 'partner-tasks' THEN 1 ELSE 0 END, SYSDATETIMEOFFSET()
FROM dbo.ProductFeature f WHERE f.ProductId = @ProductId AND f.FeatureCode IN ('availability', 'brand-promotion', 'partner-tasks', 'brand-partner', 'apartment-listings')
  AND NOT EXISTS (SELECT 1 FROM dbo.ProductRoleAccess a WHERE a.ProductRoleId = @Admin AND a.ProductFeatureId = f.Id AND (a.FeaturePageId IS NULL OR a.FeaturePageId = 0));
-- then the page rows this script added (only those that were not in the 'before' output)
DELETE a FROM dbo.ProductRoleAccess a JOIN dbo.ProductFeature f ON f.Id = a.ProductFeatureId JOIN dbo.FeaturePage p ON p.Id = a.FeaturePageId
WHERE a.ProductRoleId = @Admin AND f.ProductId = @ProductId AND p.IsDeleted = 0
  AND p.Slug IN ('availability/forecast', 'availability/bookings/{id}', 'promote/requests', 'promote/requests/{id}', 'tasks/add', 'tasks/{id}', 'apartments/add', 'apartments/{id}/edit')
  AND a.Id NOT IN (/* AccessId values of the 'before' output */ 0);
-- Categories: put each row back from the 'before' menu output (ParentId, DisplayOrder, IsVisible), run the menu SELECT of the precheck BEFORE the script and keep it.
-- The categories this script created (OVERVIEW, PEOPLE, APARTMENTS, WORK, PROMOTIONS, ACCOUNT) are switched off:
UPDATE dbo.ProductNavigation SET IsDeleted = 1 WHERE ProductId = @ProductId AND Platform = 3 AND NavigationType = 1 AND Name IN (N'OVERVIEW', N'PEOPLE', N'APARTMENTS', N'WORK', N'PROMOTIONS', N'ACCOUNT') AND CreatedAt >= '2026-12-28';
UPDATE dbo.ProductNavigation SET Name = N'My profile' WHERE ProductId = @ProductId AND Platform = 3 AND Route = 'admin/profile' AND Name = N'Profile photo';
-- Menus, button, profile page: switched off (soft), nothing erased
UPDATE dbo.ProductNavigation SET IsDeleted = 1 WHERE ProductId = @ProductId AND Route IN ('account/profile') AND Platform = 3 AND CreatedAt >= '2026-12-28';
UPDATE f SET f.IsDeleted = 1 FROM dbo.PageField f JOIN dbo.PageSection s ON s.Id = f.PageSectionId JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId
  WHERE f.EntityFieldName = 'AddApartment' AND p.Slug = 'admin/apartments';
UPDATE dbo.FeaturePage SET IsDeleted = 1 WHERE Slug = 'account/profile';
COMMIT;
*/

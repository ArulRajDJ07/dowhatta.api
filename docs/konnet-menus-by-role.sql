/* Konnet draft metadata (PlatformDB): each role's menu shows its own pages, and the Field Partner's Map page lists its tasks.
   Data only, nothing published. Idempotent, one transaction, undo block at the end (run by hand).

   Why: the web's menu shows every menu entry whose page the user may open, whatever category it sits in. So
   - Admin, who held whole features of the partner and brand screens (read only), saw their menus too: My Tasks, Map,
     Listings, Bookings, Forecast, Brand Dashboard, Promote, Create Post and Requests twice;
   - the Brand saw "Requests" twice, once from its own menu and once from the Apartment Partner's (same page).

   1. Admin (role Admin) keeps every page it uses and loses the others. Whole-feature rows are replaced by page rows:
        availability     -> availability/forecast, availability/bookings/{id}           (was: the whole feature, view)
        brand-promotion  -> promote/requests, promote/requests/{id}                     (was: the whole feature, view)
        partner-tasks    -> tasks/add, tasks/{id}                                       (was: the whole feature, edit)
        brand-partner, apartment-listings -> nothing (Admin has its own Apartments page) (was: the whole feature, view)
      admin-dashboard, field-partners and apartment-management stay whole. Admin can no longer open My Tasks, Map,
      Enable Listings, Available Bookings, the Brand's pages, Promote, Booking Details or Create Post (none of them is
      an Admin screen; the API decides what data Admin may read, not this).
   2. The Apartment Partner's own "Requests" entry is removed: the Brand Partner's "Requests" entry opens the same page
      and shows for the Apartment Partner too (it may open that page), so each role sees Requests once.
   3. Map page (route "map", when konnet-maps.sql has made it): the task title, place, date and status under the map, as
      on My Tasks, so the list under the map is no longer empty. */
SET XACT_ABORT ON;
SET NOCOUNT ON;
DECLARE @Now datetimeoffset = SYSDATETIMEOFFSET();
DECLARE @ProductId int = (SELECT Id FROM dbo.Product WHERE Code = 'KONNET' AND IsDeleted = 0);
IF @ProductId IS NULL THROW 50001, 'No live product with code KONNET', 1;
DECLARE @Admin int = (SELECT TOP 1 Id FROM dbo.ProductRole WHERE ProductId = @ProductId AND RoleKey = 'Admin' AND IsDeleted = 0 ORDER BY Id);
IF @Admin IS NULL THROW 50002, 'Role Admin not found', 1;

DECLARE @Feature TABLE (Code nvarchar(100), Id int);
INSERT @Feature SELECT FeatureCode, Id FROM dbo.ProductFeature WHERE ProductId = @ProductId
  AND FeatureCode IN ('availability', 'brand-promotion', 'partner-tasks', 'brand-partner', 'apartment-listings');
IF (SELECT COUNT(*) FROM @Feature) <> 5 THROW 50003, 'A Konnet feature is missing', 1;

/* The pages Admin keeps in those features. */
DECLARE @Keep TABLE (Code nvarchar(100), Slug nvarchar(200), CanEdit bit, PageId int);
INSERT @Keep (Code, Slug, CanEdit) VALUES
  ('availability', 'availability/forecast', 0), ('availability', 'availability/bookings/{id}', 0),
  ('brand-promotion', 'promote/requests', 0), ('brand-promotion', 'promote/requests/{id}', 0),
  ('partner-tasks', 'tasks/add', 1), ('partner-tasks', 'tasks/{id}', 1);
UPDATE k SET k.PageId = p.Id FROM @Keep k JOIN @Feature f ON f.Code = k.Code
  JOIN dbo.FeaturePage p ON p.ProductFeatureId = f.Id AND p.Slug = k.Slug AND p.IsDeleted = 0;
IF EXISTS (SELECT 1 FROM @Keep WHERE PageId IS NULL) THROW 50004, 'A page Admin keeps is missing (run konnet-booking-views.sql and konnet-brand-approval-and-campaigns.sql first)', 1;

/* BEFORE: what Admin holds now. */
SELECT 'before' AS [When], f.Code, a.FeaturePageId, a.CanEdit FROM dbo.ProductRoleAccess a JOIN @Feature f ON f.Id = a.ProductFeatureId WHERE a.ProductRoleId = @Admin;

BEGIN TRAN;

/* 1. Admin: page rows first, then drop the whole-feature rows. */
INSERT dbo.ProductRoleAccess (ProductRoleId, ProductFeatureId, FeaturePageId, CanEdit, CreatedAt)
SELECT @Admin, f.Id, k.PageId, k.CanEdit, @Now FROM @Keep k JOIN @Feature f ON f.Code = k.Code
WHERE NOT EXISTS (SELECT 1 FROM dbo.ProductRoleAccess a WHERE a.ProductRoleId = @Admin AND a.ProductFeatureId = f.Id AND a.FeaturePageId = k.PageId);
DELETE a FROM dbo.ProductRoleAccess a JOIN @Feature f ON f.Id = a.ProductFeatureId
WHERE a.ProductRoleId = @Admin AND (a.FeaturePageId IS NULL OR a.FeaturePageId = 0);

/* 2. One "Requests" entry: drop the Apartment Partner's when the Brand Partner's opens the same page. */
UPDATE n SET n.IsDeleted = 1, n.ModifiedAt = @Now
FROM dbo.ProductNavigation n JOIN dbo.ProductNavigation g ON g.Id = n.ParentId
WHERE n.ProductId = @ProductId AND n.Route = 'promote/requests' AND n.IsDeleted = 0 AND g.Name = 'Apartment Partner'
  AND EXISTS (SELECT 1 FROM dbo.ProductNavigation b JOIN dbo.ProductNavigation bg ON bg.Id = b.ParentId
              WHERE b.ProductId = @ProductId AND b.Route = 'promote/requests' AND b.IsDeleted = 0 AND b.Platform = n.Platform AND bg.Name = 'Brand Partner');

/* 3. Map page: the task rows under the map (only when the page exists). */
DECLARE @MapSection int = (SELECT TOP 1 s.Id FROM dbo.PageSection s JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId
  JOIN @Feature f ON f.Id = p.ProductFeatureId AND f.Code = 'partner-tasks'
  WHERE p.Slug = 'map' AND p.IsDeleted = 0 AND s.IsDeleted = 0 AND s.PageTitle = 'Task map' ORDER BY s.Id);
DECLARE @StatusOptions nvarchar(max) = N'[{"Text":"Completed","Value":"Completed","Style":"success"},{"Text":"Check-in","Value":"Check-in","Style":"success"},{"Text":"In Progress","Value":"In Progress","Style":"info"},{"Text":"Pending","Value":"Pending","Style":"warning"}]';
IF @MapSection IS NOT NULL
BEGIN
  INSERT dbo.PageField (PageSectionId, FieldName, FieldType, EntityFieldName, OptionsJson, DisplayOrder, IsRequired, IsVisible, IsReadOnly, Row, Width, IsActive, IsDeleted, CreatedAt)
  SELECT @MapSection, v.Name, v.Type, v.Entity, v.Options, v.N, 0, 1, 1, 1, 3, 1, 0, @Now
  FROM (VALUES (N'Task', 1, 'Title', NULL, 2), (N'Location', 1, 'Location', NULL, 3), (N'Date', 7, 'ScheduledDate', NULL, 4), (N'Status', 1, 'Status', @StatusOptions, 5))
       v(Name, Type, Entity, Options, N)
  WHERE NOT EXISTS (SELECT 1 FROM dbo.PageField x WHERE x.PageSectionId = @MapSection AND x.EntityFieldName = v.Entity AND x.IsDeleted = 0);
END;

COMMIT;

/* AFTER */
SELECT 'after' AS [When], f.Code, a.FeaturePageId, a.CanEdit FROM dbo.ProductRoleAccess a JOIN @Feature f ON f.Id = a.ProductFeatureId WHERE a.ProductRoleId = @Admin;
SELECT n.Id, g.Name AS [Group], n.Name, n.Route, n.IsDeleted FROM dbo.ProductNavigation n JOIN dbo.ProductNavigation g ON g.Id = n.ParentId WHERE n.ProductId = @ProductId AND n.Route = 'promote/requests';
SELECT f.FieldName, f.EntityFieldName, f.DisplayOrder FROM dbo.PageField f WHERE f.PageSectionId = @MapSection AND f.IsDeleted = 0 ORDER BY f.DisplayOrder;
GO

/* ---------- Undo (run by hand) ----------
SET XACT_ABORT ON;
DECLARE @ProductId int = (SELECT Id FROM dbo.Product WHERE Code = 'KONNET' AND IsDeleted = 0);
DECLARE @Admin int = (SELECT TOP 1 Id FROM dbo.ProductRole WHERE ProductId = @ProductId AND RoleKey = 'Admin' AND IsDeleted = 0 ORDER BY Id);
BEGIN TRAN;
-- Admin: the whole features again (as before: partner-tasks edit, the others view), then drop the page rows this script added.
INSERT dbo.ProductRoleAccess (ProductRoleId, ProductFeatureId, FeaturePageId, CanEdit, CreatedAt)
SELECT @Admin, f.Id, NULL, CASE WHEN f.FeatureCode = 'partner-tasks' THEN 1 ELSE 0 END, SYSDATETIMEOFFSET()
FROM dbo.ProductFeature f WHERE f.ProductId = @ProductId AND f.FeatureCode IN ('availability', 'brand-promotion', 'partner-tasks', 'brand-partner', 'apartment-listings')
  AND NOT EXISTS (SELECT 1 FROM dbo.ProductRoleAccess a WHERE a.ProductRoleId = @Admin AND a.ProductFeatureId = f.Id AND (a.FeaturePageId IS NULL OR a.FeaturePageId = 0));
DELETE a FROM dbo.ProductRoleAccess a JOIN dbo.ProductFeature f ON f.Id = a.ProductFeatureId JOIN dbo.FeaturePage p ON p.Id = a.FeaturePageId
WHERE a.ProductRoleId = @Admin AND f.ProductId = @ProductId
  AND p.Slug IN ('availability/forecast', 'availability/bookings/{id}', 'promote/requests', 'promote/requests/{id}', 'tasks/add', 'tasks/{id}');
-- The Apartment Partner's Requests entry back.
UPDATE n SET n.IsDeleted = 0 FROM dbo.ProductNavigation n JOIN dbo.ProductNavigation g ON g.Id = n.ParentId
WHERE n.ProductId = @ProductId AND n.Route = 'promote/requests' AND g.Name = 'Apartment Partner';
-- Map page rows off.
UPDATE f SET f.IsDeleted = 1 FROM dbo.PageField f JOIN dbo.PageSection s ON s.Id = f.PageSectionId JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId
WHERE p.Slug = 'map' AND s.PageTitle = 'Task map' AND f.EntityFieldName IN ('Title', 'Location', 'ScheduledDate', 'Status') AND f.IsDeleted = 0;
COMMIT;
*/

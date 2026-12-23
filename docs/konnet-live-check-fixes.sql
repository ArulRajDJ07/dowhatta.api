/* Konnet draft metadata (PlatformDB): fixes from the live check of snapshot 8. Data only, no schema change, draft
   rows only: nothing is published. Idempotent. One transaction; aborts with no change if KONNET, the admin dashboard
   page or its feature is missing. Publish Konnet afterwards to get the changes.

   1. Admin on Mobile: admin/dashboard was only on the Admin Portal menu, so on Mobile the role landing did not fit.
      Adds a Mobile category "Admin" with one menu "Dashboard" (admin/dashboard) linked to the dashboard page.
      Needs the API of this change too (a user with a role no longer falls back to the onboarding entry page).
   2. Section 17 (admin/dashboard, "Field partner activity"): adds "list":{"emptyText":"No task locations today"} to its
      WorkflowJson and keeps everything else in it. */
SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;

DECLARE @ProductId int = (SELECT Id FROM dbo.Product WHERE Code = 'KONNET' AND IsDeleted = 0);
IF @ProductId IS NULL THROW 50001, 'No live product with code KONNET', 1;
DECLARE @Now datetimeoffset = SYSDATETIMEOFFSET();

DECLARE @FeatureId int = (SELECT Id FROM dbo.ProductFeature WHERE ProductId = @ProductId AND FeatureCode = 'admin-dashboard' AND IsDeleted = 0);
IF @FeatureId IS NULL THROW 50002, 'Feature admin-dashboard not found', 1;
DECLARE @PageId int = (SELECT TOP 1 Id FROM dbo.FeaturePage WHERE ProductFeatureId = @FeatureId AND Slug = 'admin/dashboard' AND IsDeleted = 0);
IF @PageId IS NULL THROW 50003, 'Page admin/dashboard not found', 1;
DECLARE @PortalAdmin int = (SELECT TOP 1 Id FROM dbo.ProductNavigation WHERE ProductId = @ProductId AND NavigationType = 1 AND Name = 'Admin' AND Platform <> 3 AND IsDeleted = 0 ORDER BY Id);
IF @PortalAdmin IS NULL THROW 50004, 'The Admin menu category was not found', 1;

BEGIN TRAN;

/* ---------- 1. Admin Dashboard on the Mobile menu. Platform 3 = Mobile, NavigationType 1 = category, 2 = menu. ---------- */
IF NOT EXISTS (SELECT 1 FROM dbo.ProductNavigation WHERE ProductId = @ProductId AND NavigationType = 1 AND Name = 'Admin' AND Platform = 3 AND IsDeleted = 0)
  INSERT dbo.ProductNavigation (ProductId, Platform, ParentId, NavigationType, NavigationGroup, Name, Icon, Route, DisplayOrder, IsVisible, IsActive, IsDeleted, CreatedAt)
  SELECT ProductId, 3, NULL, 1, NavigationGroup, 'Admin', Icon, NULL, DisplayOrder, 1, 1, 0, @Now
  FROM dbo.ProductNavigation WHERE Id = @PortalAdmin;
DECLARE @MobileAdmin int = (SELECT TOP 1 Id FROM dbo.ProductNavigation WHERE ProductId = @ProductId AND NavigationType = 1 AND Name = 'Admin' AND Platform = 3 AND IsDeleted = 0 ORDER BY Id);

IF NOT EXISTS (SELECT 1 FROM dbo.ProductNavigation WHERE ProductId = @ProductId AND NavigationType = 2 AND Platform = 3 AND Route = 'admin/dashboard' AND IsDeleted = 0)
  INSERT dbo.ProductNavigation (ProductId, Platform, ParentId, NavigationType, NavigationGroup, Name, Icon, Route, DisplayOrder, IsVisible, IsActive,
                                ProductFeatureId, FeaturePageId, IsDeleted, CreatedAt)
  SELECT @ProductId, 3, @MobileAdmin, 2, c.NavigationGroup, 'Dashboard', 'home', 'admin/dashboard', 1, 1, 1, @FeatureId, @PageId, 0, @Now
  FROM dbo.ProductNavigation c WHERE c.Id = @MobileAdmin;

/* ---------- 2. Empty text of the admin map list ---------- */
IF NOT EXISTS (SELECT 1 FROM dbo.PageSection WHERE Id = 17 AND FeaturePageId = @PageId AND IsDeleted = 0)
  THROW 50005, 'PageSection 17 is not on page admin/dashboard', 1;
IF ISJSON((SELECT WorkflowJson FROM dbo.PageSection WHERE Id = 17)) <> 1
  THROW 50006, 'PageSection 17 has no valid WorkflowJson to extend', 1;

UPDATE dbo.PageSection
SET WorkflowJson = CASE WHEN JSON_QUERY(WorkflowJson, '$.list') IS NULL
                        THEN JSON_MODIFY(WorkflowJson, '$.list', JSON_QUERY(N'{"emptyText":"No task locations today"}'))
                        ELSE JSON_MODIFY(WorkflowJson, '$.list.emptyText', N'No task locations today') END,
    ModifiedAt = @Now
WHERE Id = 17 AND ISNULL(JSON_VALUE(WorkflowJson, '$.list.emptyText'), N'') <> N'No task locations today';

COMMIT;

SELECT n.Id, n.Platform, n.NavigationType, n.Name, n.Route, n.ParentId FROM dbo.ProductNavigation n
WHERE n.ProductId = @ProductId AND n.IsDeleted = 0 AND (n.Route = 'admin/dashboard' OR (n.NavigationType = 1 AND n.Name = 'Admin'));
SELECT Id, WorkflowJson FROM dbo.PageSection WHERE Id = 17;

/* Konnet draft metadata (PlatformDB): the partner home summaries drawn like the Admin home tiles.
   Data only, draft rows only (nothing is published), idempotent, one transaction. No schema change, no web change:
   it uses the section layout option and the "konnet-stat-tiles" / "konnet-activity" classes the Admin home already uses.
   NOT run on any database yet. Run with sqlcmd -f 65001 (UTF-8); publish Konnet afterwards. Undo: the block at the end.

   1. Apartment Partner home, section "Summary": was five plain labels (My apartments, Listed for booking, Upcoming
      bookings, Pending, Upcoming amount). Now four 2x2 stat tiles as on the Admin home (icon, label, the count drawn large,
      a tap opens the page it counts): My apartments -> apartments, Listed for booking -> availability,
      Upcoming bookings and Pending -> availability/bookings. The amount cannot be a tile note (the API sends 750.0 and a
      note prints the number as it is), so it becomes its own small card under the tiles, drawn as a currency like before (its label is "Total" so the heading is not repeated).
   2. Field Partner home: its sections get the Admin look (class "konnet-admin": tinted page, white cards), and
      "Today's progress" becomes the same plain card with the numbers and a thin bar that the Admin home uses for
      "Field partner activity" (class "konnet-activity"), in place of the dark ring. Its quick-action tiles are not changed.
   Counts shown are what the home endpoints send today; the wrong counts of the Apartment Partner home are API PR 82. */
SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;

DECLARE @ProductId int = (SELECT Id FROM dbo.Product WHERE Code = 'KONNET' AND IsDeleted = 0);
IF @ProductId IS NULL THROW 50001, 'No live product with code KONNET', 1;
DECLARE @Now datetimeoffset = SYSDATETIMEOFFSET();
DECLARE @AptHome int = (SELECT TOP 1 p.Id FROM dbo.FeaturePage p JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId
                        WHERE f.ProductId = @ProductId AND f.IsDeleted = 0 AND p.IsDeleted = 0 AND p.Slug = 'home/apartment-partner');
DECLARE @FpHome int = (SELECT TOP 1 p.Id FROM dbo.FeaturePage p JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId
                       WHERE f.ProductId = @ProductId AND f.IsDeleted = 0 AND p.IsDeleted = 0 AND p.Slug = 'home/field-partner');
IF @AptHome IS NULL OR @FpHome IS NULL THROW 50002, 'A partner home page is missing (run docs/konnet/v5/01-konnet-v5-metadata.sql first)', 1;
DECLARE @Summary int = (SELECT TOP 1 Id FROM dbo.PageSection WHERE FeaturePageId = @AptHome AND PageTitle = 'Summary' AND IsDeleted = 0 ORDER BY Id);
IF @Summary IS NULL THROW 50003, 'Section Summary of home/apartment-partner is missing', 1;
DECLARE @Home nvarchar(200) = N'/api/product/konnet/home/apartment-partner';
DECLARE @TilesFlow nvarchar(max) = N'{"events":{"OnLoad":[{"action":"callApi","url":"' + @Home + N'","httpMethod":"GET","bindAs":"object"}]},"section":{"cssClass":"konnet-admin konnet-stat-tiles"}}';
DECLARE @AmountFlow nvarchar(max) = N'{"events":{"OnLoad":[{"action":"callApi","url":"' + @Home + N'","httpMethod":"GET","resultPath":"summary","bindAs":"object"}]},"section":{"cssClass":"konnet-admin"}}';

BEGIN TRAN;

/* 1a. The amount: its own section right after the tiles (later sections move down one place, once). */
IF NOT EXISTS (SELECT 1 FROM dbo.PageSection WHERE FeaturePageId = @AptHome AND PageTitle = N'Upcoming amount' AND IsDeleted = 0)
BEGIN
  DECLARE @Order int = (SELECT DisplayOrder FROM dbo.PageSection WHERE Id = @Summary);
  UPDATE dbo.PageSection SET DisplayOrder = DisplayOrder + 1, ModifiedAt = @Now WHERE FeaturePageId = @AptHome AND IsDeleted = 0 AND DisplayOrder > @Order;
  INSERT dbo.PageSection (FeaturePageId, PageTitle, EntityName, DisplayOrder, IsVisible, LayoutTemplate, WorkflowJson, IsPublic, IsActive, CreatedAt, IsDeleted)
  VALUES (@AptHome, N'Upcoming amount', N'ApartmentAvailability', @Order + 1, 1, NULL, @AmountFlow, 0, 1, @Now, 0);
END
DECLARE @Amount int = (SELECT TOP 1 Id FROM dbo.PageSection WHERE FeaturePageId = @AptHome AND PageTitle = N'Upcoming amount' AND IsDeleted = 0 ORDER BY Id);
IF EXISTS (SELECT 1 FROM dbo.PageField WHERE PageSectionId = @Summary AND EntityFieldName = N'UpcomingAmount' AND IsDeleted = 0)
   AND NOT EXISTS (SELECT 1 FROM dbo.PageField WHERE PageSectionId = @Amount AND EntityFieldName = N'UpcomingAmount' AND IsDeleted = 0)
  INSERT dbo.PageField (PageSectionId, FieldName, FieldType, EntityFieldName, DisplayOrder, IsRequired, IsVisible, IsReadOnly, Row, Width, IsActive, IsDeleted, CreatedAt)
  VALUES (@Amount, N'Total', 41, N'UpcomingAmount', 1, 0, 1, 1, 1, 12, 1, 0, @Now);
UPDATE dbo.PageField SET IsDeleted = 1, ModifiedAt = @Now WHERE PageSectionId = @Summary AND EntityFieldName = N'UpcomingAmount' AND IsDeleted = 0;
-- A first version of this script labelled the field "Upcoming amount", which repeated the heading.
UPDATE dbo.PageField SET FieldName = N'Total', ModifiedAt = @Now WHERE PageSectionId = @Amount AND EntityFieldName = N'UpcomingAmount' AND FieldName = N'Upcoming amount' AND IsDeleted = 0;

/* 1b. Summary as Tiles. A tile: label, route (Value), icon (Placeholder), count as its note (Tooltip). */
UPDATE dbo.PageSection SET LayoutTemplate = 7, WorkflowJson = @TilesFlow, ModifiedAt = @Now WHERE Id = @Summary AND (ISNULL(LayoutTemplate, 0) <> 7 OR WorkflowJson <> @TilesFlow);
UPDATE fd SET fd.FieldType = 60, fd.FieldName = t.Label, fd.Value = t.Route, fd.Placeholder = t.Icon, fd.Tooltip = t.Note,
              fd.Row = t.Row, fd.Width = 6, fd.IsVisible = 1, fd.ModifiedAt = @Now
FROM dbo.PageField fd
JOIN (VALUES (N'Apartments',       N'My Apartments',     N'apartments',            N'fas fa-building',       N'{summary.apartments}',      1),
             (N'Listed',           N'Listed for booking', N'availability',          N'fas fa-bullhorn',       N'{summary.listed}',          1),
             (N'UpcomingBookings', N'Upcoming bookings', N'availability/bookings', N'fas fa-clipboard-list', N'{summary.upcomingBookings}', 2),
             (N'PendingBookings',  N'Pending',           N'availability/bookings', N'fas fa-clock',          N'{summary.pendingBookings}',  2)
     ) t(E, Label, Route, Icon, Note, Row) ON t.E = fd.EntityFieldName
WHERE fd.PageSectionId = @Summary AND fd.IsDeleted = 0;

/* 2. Field Partner home: the Admin look. "konnet-admin" on every visible section (other workflow keys kept). */
DECLARE @Progress int = (SELECT TOP 1 Id FROM dbo.PageSection WHERE FeaturePageId = @FpHome AND PageTitle = N'Today''s progress' AND IsDeleted = 0 ORDER BY Id);
IF @Progress IS NULL THROW 50004, 'Section Today''s progress of home/field-partner is missing', 1;
UPDATE s SET WorkflowJson = JSON_MODIFY(CASE WHEN ISJSON(s.WorkflowJson) = 1 THEN s.WorkflowJson ELSE N'{}' END, '$.section',
                 JSON_QUERY(CASE WHEN s.Id = @Progress THEN N'{"cssClass":"konnet-admin konnet-activity"}' ELSE N'{"cssClass":"konnet-admin"}' END)), s.ModifiedAt = @Now
FROM dbo.PageSection s
WHERE s.FeaturePageId = @FpHome AND s.IsDeleted = 0 AND s.IsVisible = 1 AND JSON_VALUE(s.WorkflowJson, '$.section.cssClass') IS NULL;
-- Today's progress: plain card (numbers and a thin bar), the Admin activity card's labels.
UPDATE dbo.PageSection SET LayoutTemplate = NULL, ModifiedAt = @Now WHERE Id = @Progress AND LayoutTemplate = 6;
UPDATE dbo.PageField SET FieldName = N'Done today', ModifiedAt = @Now WHERE PageSectionId = @Progress AND EntityFieldName = N'Completed' AND FieldName = N'Completed' AND IsDeleted = 0;
UPDATE dbo.PageField SET FieldName = N'Tasks today', ModifiedAt = @Now WHERE PageSectionId = @Progress AND EntityFieldName = N'Total' AND FieldName = N'Tasks' AND IsDeleted = 0;

COMMIT;

SELECT p.Slug, s.DisplayOrder, s.PageTitle, s.LayoutTemplate, s.IsVisible, JSON_VALUE(s.WorkflowJson, '$.section.cssClass') AS CssClass
FROM dbo.PageSection s JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId
WHERE s.FeaturePageId IN (@AptHome, @FpHome) AND s.IsDeleted = 0 ORDER BY p.Slug, s.DisplayOrder;

/* Undo (run by hand, then publish): the earlier summaries back.
DECLARE @ProductId int = (SELECT Id FROM dbo.Product WHERE Code = 'KONNET' AND IsDeleted = 0);
DECLARE @A int = (SELECT TOP 1 p.Id FROM dbo.FeaturePage p JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId WHERE f.ProductId = @ProductId AND p.Slug = 'home/apartment-partner' AND p.IsDeleted = 0);
DECLARE @F int = (SELECT TOP 1 p.Id FROM dbo.FeaturePage p JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId WHERE f.ProductId = @ProductId AND p.Slug = 'home/field-partner' AND p.IsDeleted = 0);
DECLARE @S int = (SELECT TOP 1 Id FROM dbo.PageSection WHERE FeaturePageId = @A AND PageTitle = 'Summary' AND IsDeleted = 0 ORDER BY Id);
DECLARE @M int = (SELECT TOP 1 Id FROM dbo.PageSection WHERE FeaturePageId = @A AND PageTitle = 'Upcoming amount' AND IsDeleted = 0 ORDER BY Id);
BEGIN TRAN;
UPDATE dbo.PageField SET IsDeleted = 0, ModifiedAt = SYSDATETIMEOFFSET() WHERE PageSectionId = @S AND EntityFieldName = 'UpcomingAmount' AND IsDeleted = 1;
UPDATE dbo.PageField SET IsDeleted = 1 WHERE PageSectionId = @M AND IsDeleted = 0;
UPDATE dbo.PageSection SET IsDeleted = 1 WHERE Id = @M;
UPDATE dbo.PageSection SET DisplayOrder = DisplayOrder - 1 WHERE FeaturePageId = @A AND IsDeleted = 0 AND DisplayOrder > (SELECT DisplayOrder FROM dbo.PageSection WHERE Id = @S) AND @M IS NOT NULL;
UPDATE dbo.PageSection SET LayoutTemplate = NULL,
  WorkflowJson = N'{"events":{"OnLoad":[{"action":"callApi","url":"/api/product/konnet/home/apartment-partner","httpMethod":"GET","resultPath":"summary","bindAs":"object"}]}}' WHERE Id = @S;
UPDATE f SET FieldType = CASE WHEN EntityFieldName = 'UpcomingAmount' THEN 41 ELSE 2 END, Value = NULL, Placeholder = NULL, Tooltip = NULL,
  FieldName = CASE EntityFieldName WHEN 'Apartments' THEN 'My apartments' WHEN 'Listed' THEN 'Listed for booking' ELSE FieldName END,
  Row = CASE WHEN EntityFieldName IN ('Apartments','Listed') THEN 1 WHEN EntityFieldName IN ('UpcomingBookings','PendingBookings') THEN 2 ELSE 3 END
FROM dbo.PageField f WHERE f.PageSectionId = @S AND f.IsDeleted = 0;
UPDATE dbo.PageSection SET WorkflowJson = JSON_MODIFY(WorkflowJson, '$.section', NULL)
  WHERE FeaturePageId = @F AND IsDeleted = 0 AND ISJSON(WorkflowJson) = 1 AND JSON_VALUE(WorkflowJson, '$.section.cssClass') IN ('konnet-admin', 'konnet-admin konnet-activity');
UPDATE dbo.PageSection SET LayoutTemplate = 6 WHERE FeaturePageId = @F AND PageTitle = N'Today''s progress' AND IsDeleted = 0;
UPDATE dbo.PageField SET FieldName = N'Completed' WHERE EntityFieldName = N'Completed' AND FieldName = N'Done today' AND PageSectionId IN (SELECT Id FROM dbo.PageSection WHERE FeaturePageId = @F);
UPDATE dbo.PageField SET FieldName = N'Tasks' WHERE EntityFieldName = N'Total' AND FieldName = N'Tasks today' AND PageSectionId IN (SELECT Id FROM dbo.PageSection WHERE FeaturePageId = @F);
COMMIT;
*/

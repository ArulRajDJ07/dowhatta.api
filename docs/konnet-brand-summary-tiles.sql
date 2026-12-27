/* Konnet draft metadata (PlatformDB): a Summary for the Brand Partner home (brand/dashboard), drawn like the Admin and
   partner tiles (see konnet-partner-summary-tiles.sql). Data only, draft rows only (nothing is published), idempotent,
   one transaction. NOT run on any database yet. Run with sqlcmd -f 65001; publish Konnet afterwards. Undo: the block at the end.
   NEEDS the Product API with GET api/product/konnet/home/brand-partner (this branch): without it the tiles show no numbers.

   New section "Summary" above "My bookings": three tiles, Upcoming bookings, Pending and Confirmed, and under them a small
   card "Upcoming amount" (a tile note would print 450.0). Counts are the signed-in brand's bookings from today that are
   still on: Pending and Confirmed. Cancelled ones (cancelled by the brand, or declined by the apartment) are never counted,
   as on the Apartment Partner home (API PR 82). "My bookings" itself is not changed. */
SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;

DECLARE @ProductId int = (SELECT Id FROM dbo.Product WHERE Code = 'KONNET' AND IsDeleted = 0);
IF @ProductId IS NULL THROW 50001, 'No live product with code KONNET', 1;
DECLARE @Now datetimeoffset = SYSDATETIMEOFFSET();
DECLARE @Page int = (SELECT TOP 1 p.Id FROM dbo.FeaturePage p JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId
                     WHERE f.ProductId = @ProductId AND f.IsDeleted = 0 AND p.IsDeleted = 0 AND p.Slug = 'brand/dashboard');
IF @Page IS NULL THROW 50002, 'Page brand/dashboard is missing', 1;
DECLARE @Bookings int = (SELECT TOP 1 Id FROM dbo.PageSection WHERE FeaturePageId = @Page AND PageTitle = 'My bookings' AND IsDeleted = 0 ORDER BY Id);
IF @Bookings IS NULL THROW 50003, 'Section My bookings of brand/dashboard is missing', 1;
DECLARE @Home nvarchar(200) = N'/api/product/konnet/home/brand-partner';
DECLARE @TilesFlow nvarchar(max) = N'{"events":{"OnLoad":[{"action":"callApi","url":"' + @Home + N'","httpMethod":"GET","bindAs":"object"}]},"section":{"cssClass":"konnet-admin konnet-stat-tiles"}}';
DECLARE @AmountFlow nvarchar(max) = N'{"events":{"OnLoad":[{"action":"callApi","url":"' + @Home + N'","httpMethod":"GET","resultPath":"summary","bindAs":"object"}]},"section":{"cssClass":"konnet-admin"}}';

BEGIN TRAN;

/* Both new sections go above "My bookings": orders -2 and -1 (as on the Admin dashboard), "My bookings" keeps its own. */
IF NOT EXISTS (SELECT 1 FROM dbo.PageSection WHERE FeaturePageId = @Page AND PageTitle = N'Summary' AND IsDeleted = 0)
  INSERT dbo.PageSection (FeaturePageId, PageTitle, EntityName, DisplayOrder, IsVisible, LayoutTemplate, WorkflowJson, IsPublic, IsActive, CreatedAt, IsDeleted)
  VALUES (@Page, N'Summary', N'Booking', -2, 1, 7, @TilesFlow, 0, 1, @Now, 0);
IF NOT EXISTS (SELECT 1 FROM dbo.PageSection WHERE FeaturePageId = @Page AND PageTitle = N'Upcoming amount' AND IsDeleted = 0)
  INSERT dbo.PageSection (FeaturePageId, PageTitle, EntityName, DisplayOrder, IsVisible, LayoutTemplate, WorkflowJson, IsPublic, IsActive, CreatedAt, IsDeleted)
  VALUES (@Page, N'Upcoming amount', N'Booking', -1, 1, NULL, @AmountFlow, 0, 1, @Now, 0);
DECLARE @Summary int = (SELECT TOP 1 Id FROM dbo.PageSection WHERE FeaturePageId = @Page AND PageTitle = N'Summary' AND IsDeleted = 0 ORDER BY Id);
DECLARE @Amount int = (SELECT TOP 1 Id FROM dbo.PageSection WHERE FeaturePageId = @Page AND PageTitle = N'Upcoming amount' AND IsDeleted = 0 ORDER BY Id);

/* A tile: label, route (Value), icon (Placeholder), the count as its note (Tooltip). */
DECLARE @t TABLE (E nvarchar(100), Label nvarchar(100), Route nvarchar(100), Icon nvarchar(100), Note nvarchar(200), Ord int, Row int, Width int);
INSERT @t VALUES (N'UpcomingBookings', N'Upcoming bookings', N'brand/dashboard', N'fas fa-clipboard-list', N'{summary.upcomingBookings}', 1, 1, 6),
                 (N'PendingBookings',  N'Pending',           N'brand/dashboard', N'fas fa-clock',          N'{summary.pending}',          2, 1, 6),
                 (N'ConfirmedBookings',N'Confirmed',         N'brand/dashboard', N'fas fa-building',       N'{summary.confirmed}',        3, 2, 12);
INSERT dbo.PageField (PageSectionId, FieldName, FieldType, EntityFieldName, Value, Placeholder, Tooltip, DisplayOrder, IsRequired, IsVisible, IsReadOnly, Row, Width, IsActive, IsDeleted, CreatedAt)
SELECT @Summary, t.Label, 60, t.E, t.Route, t.Icon, t.Note, t.Ord, 0, 1, 1, t.Row, t.Width, 1, 0, @Now FROM @t t
WHERE NOT EXISTS (SELECT 1 FROM dbo.PageField x WHERE x.PageSectionId = @Summary AND x.EntityFieldName = t.E AND x.IsDeleted = 0);
IF NOT EXISTS (SELECT 1 FROM dbo.PageField WHERE PageSectionId = @Amount AND EntityFieldName = N'UpcomingAmount' AND IsDeleted = 0)
  INSERT dbo.PageField (PageSectionId, FieldName, FieldType, EntityFieldName, DisplayOrder, IsRequired, IsVisible, IsReadOnly, Row, Width, IsActive, IsDeleted, CreatedAt)
  VALUES (@Amount, N'Total', 41, N'UpcomingAmount', 1, 0, 1, 1, 1, 12, 1, 0, @Now);

/* Roles: whoever may open brand/dashboard sees these sections (access is per page). */
COMMIT;

SELECT s.DisplayOrder, s.PageTitle, s.LayoutTemplate, s.IsVisible, JSON_VALUE(s.WorkflowJson, '$.section.cssClass') AS CssClass,
       (SELECT COUNT(*) FROM dbo.PageField f WHERE f.PageSectionId = s.Id AND f.IsDeleted = 0) AS Fields
FROM dbo.PageSection s WHERE s.FeaturePageId = @Page AND s.IsDeleted = 0 ORDER BY s.DisplayOrder;

/* Undo (run by hand, then publish): the two sections and their fields are removed again.
DECLARE @Page int = (SELECT TOP 1 p.Id FROM dbo.FeaturePage p JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId JOIN dbo.Product pr ON pr.Id = f.ProductId
                     WHERE pr.Code = 'KONNET' AND p.Slug = 'brand/dashboard' AND p.IsDeleted = 0);
BEGIN TRAN;
UPDATE f SET IsDeleted = 1, ModifiedAt = SYSDATETIMEOFFSET() FROM dbo.PageField f JOIN dbo.PageSection s ON s.Id = f.PageSectionId
  WHERE s.FeaturePageId = @Page AND s.PageTitle IN (N'Summary', N'Upcoming amount') AND s.IsDeleted = 0;
UPDATE dbo.PageSection SET IsDeleted = 1, ModifiedAt = SYSDATETIMEOFFSET() WHERE FeaturePageId = @Page AND PageTitle IN (N'Summary', N'Upcoming amount') AND IsDeleted = 0;
COMMIT;
*/

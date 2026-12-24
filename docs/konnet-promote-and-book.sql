/* Konnet draft metadata (PlatformDB): the deck's Promote and Booking screens for a Brand Partner. Needs dowhatta.web
   form defaults that name {{Query.x}} and chip-style choices (CssClass "higgs-chips"). Data only, nothing published,
   idempotent, one transaction.
   - Promote (page "promote", "Available apartments"): apartment cards (name; city, events, charges); a tap opens
     Booking with that apartment chosen (promote/book?apartmentId=...).
   - Booking (page "promote/book"): the apartment comes from the address, the time slots show as chips, and the
     Booking / Schedule / Notes sections read top to bottom as in the deck. */
SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;

DECLARE @ProductId int = (SELECT Id FROM dbo.Product WHERE Code = 'KONNET' AND IsDeleted = 0);
IF @ProductId IS NULL THROW 50001, 'No live product with code KONNET', 1;
DECLARE @Now datetimeoffset = SYSDATETIMEOFFSET();

DECLARE @Apartments int = (SELECT TOP 1 s.Id FROM dbo.PageSection s JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId
                           WHERE f.ProductId = @ProductId AND p.Slug = 'promote' AND s.PageTitle = 'Available apartments' AND s.IsDeleted = 0 AND p.IsDeleted = 0 ORDER BY s.Id);
DECLARE @Book int = (SELECT TOP 1 p.Id FROM dbo.FeaturePage p JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId
                     WHERE f.ProductId = @ProductId AND p.Slug = 'promote/book' AND p.IsDeleted = 0 ORDER BY p.Id);
IF @Apartments IS NULL OR @Book IS NULL THROW 50002, 'The Promote or Booking page is missing', 1;

BEGIN TRAN;

/* Promote: cards, a tap opens Booking for that apartment. */
UPDATE dbo.PageSection SET LayoutTemplate = 8, ModifiedAt = @Now WHERE Id = @Apartments AND ISNULL(LayoutTemplate, 0) <> 8;
UPDATE dbo.PageSection
SET WorkflowJson = JSON_MODIFY(WorkflowJson, '$.events.OnRowClick', JSON_QUERY(N'[{"action":"navigate","route":"promote/book?apartmentId={{Row.id}}"}]')), ModifiedAt = @Now
WHERE Id = @Apartments AND ISJSON(WorkflowJson) = 1 AND JSON_QUERY(WorkflowJson, '$.events.OnRowClick') IS NULL;

/* Booking: the apartment from the address, time slots as chips. */
UPDATE fd SET fd.Value = N'{{Query.apartmentId}}', fd.ModifiedAt = @Now
FROM dbo.PageField fd JOIN dbo.PageSection s ON s.Id = fd.PageSectionId
WHERE s.FeaturePageId = @Book AND s.IsDeleted = 0 AND fd.IsDeleted = 0 AND fd.EntityFieldName = 'ApartmentId' AND fd.Value IS NULL;
UPDATE fd SET fd.CssClass = N'higgs-chips', fd.ModifiedAt = @Now
FROM dbo.PageField fd JOIN dbo.PageSection s ON s.Id = fd.PageSectionId
WHERE s.FeaturePageId = @Book AND s.IsDeleted = 0 AND fd.IsDeleted = 0 AND fd.EntityFieldName = 'TimeSlot' AND ISNULL(fd.CssClass, N'') = N'';

COMMIT;

SELECT 'promote' AS Page, LayoutTemplate, JSON_QUERY(WorkflowJson, '$.events.OnRowClick') AS RowClick FROM dbo.PageSection WHERE Id = @Apartments;

/* Undo:
DECLARE @A int = (SELECT TOP 1 s.Id FROM dbo.PageSection s JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId JOIN dbo.Product pr ON pr.Id = f.ProductId
                  WHERE pr.Code = 'KONNET' AND p.Slug = 'promote' AND s.PageTitle = 'Available apartments' AND s.IsDeleted = 0 AND p.IsDeleted = 0 ORDER BY s.Id);
DECLARE @B int = (SELECT TOP 1 p.Id FROM dbo.FeaturePage p JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId JOIN dbo.Product pr ON pr.Id = f.ProductId
                  WHERE pr.Code = 'KONNET' AND p.Slug = 'promote/book' AND p.IsDeleted = 0 ORDER BY p.Id);
UPDATE dbo.PageSection SET LayoutTemplate = NULL, WorkflowJson = JSON_MODIFY(WorkflowJson, '$.events.OnRowClick', NULL), ModifiedAt = SYSDATETIMEOFFSET() WHERE Id = @A;
UPDATE fd SET fd.Value = NULL, fd.ModifiedAt = SYSDATETIMEOFFSET() FROM dbo.PageField fd JOIN dbo.PageSection s ON s.Id = fd.PageSectionId
WHERE s.FeaturePageId = @B AND fd.EntityFieldName = 'ApartmentId' AND fd.Value = N'{{Query.apartmentId}}';
UPDATE fd SET fd.CssClass = NULL, fd.ModifiedAt = SYSDATETIMEOFFSET() FROM dbo.PageField fd JOIN dbo.PageSection s ON s.Id = fd.PageSectionId
WHERE s.FeaturePageId = @B AND fd.EntityFieldName = 'TimeSlot' AND fd.CssClass = N'higgs-chips';
*/

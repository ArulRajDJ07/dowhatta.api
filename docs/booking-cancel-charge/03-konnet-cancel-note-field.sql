/* Konnet draft metadata (PlatformDB): shows the late-cancellation note on the brand's My bookings cards, so the brand reads
   the charge before it taps Cancel booking. The note comes from GET booking/mine ("cancelNote": empty when cancelling is
   free) and says the charge is recorded, not taken. Data only, nothing published, idempotent. NOT run by Claude on any
   database: review it, run it on dev, then republish Konnet. Needs PR 55's button and this PR's API. */
SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
BEGIN TRAN;
DECLARE @ProductId int = (SELECT Id FROM dbo.Product WHERE Code = 'KONNET' AND IsDeleted = 0);
IF @ProductId IS NULL THROW 50001, 'No live product with code KONNET', 1;
DECLARE @Section int = (SELECT TOP 1 s.Id FROM dbo.PageSection s JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId
                        JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId
                        WHERE f.ProductId = @ProductId AND p.Slug = 'brand/dashboard' AND s.PageTitle = 'My bookings'
                          AND s.IsDeleted = 0 AND p.IsDeleted = 0 ORDER BY s.Id);
IF @Section IS NULL THROW 50002, 'Section "My bookings" of brand/dashboard not found', 1;
DECLARE @Now datetimeoffset = SYSDATETIMEOFFSET();

INSERT dbo.PageField (PageSectionId, FieldName, FieldType, EntityFieldName, DisplayOrder, IsRequired, IsVisible, IsReadOnly, Row, Width, IsActive, IsDeleted, CreatedAt)
SELECT @Section, 'Cancellation', 2, 'CancelNote', 6, 0, 1, 1, 1, 12, 1, 0, @Now
WHERE NOT EXISTS (SELECT 1 FROM dbo.PageField x WHERE x.PageSectionId = @Section AND x.EntityFieldName = 'CancelNote' AND x.IsDeleted = 0);

UPDATE dbo.PageSection SET WorkflowJson = JSON_MODIFY(WorkflowJson, '$.rowActions[0].confirm', N'Cancel this booking? Any late-cancellation charge shown on the booking is recorded; the app does not take payment.')
WHERE Id = @Section AND ISJSON(WorkflowJson) = 1 AND JSON_VALUE(WorkflowJson, '$.rowActions[0].key') = 'cancel';

SELECT Id, FieldName, EntityFieldName, DisplayOrder FROM dbo.PageField WHERE PageSectionId = @Section AND IsDeleted = 0 ORDER BY DisplayOrder;
COMMIT;

/* Undo (run by hand):
BEGIN TRAN;
UPDATE f SET IsDeleted = 1 FROM dbo.PageField f JOIN dbo.PageSection s ON s.Id = f.PageSectionId JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId
  JOIN dbo.ProductFeature pf ON pf.Id = p.ProductFeatureId JOIN dbo.Product pr ON pr.Id = pf.ProductId
  WHERE pr.Code = 'KONNET' AND p.Slug = 'brand/dashboard' AND s.PageTitle = 'My bookings' AND f.EntityFieldName = 'CancelNote' AND f.IsDeleted = 0;
UPDATE s SET WorkflowJson = JSON_MODIFY(s.WorkflowJson, '$.rowActions[0].confirm', N'Cancel this booking?')
FROM dbo.PageSection s JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId JOIN dbo.ProductFeature pf ON pf.Id = p.ProductFeatureId JOIN dbo.Product pr ON pr.Id = pf.ProductId
WHERE pr.Code = 'KONNET' AND p.Slug = 'brand/dashboard' AND s.PageTitle = 'My bookings' AND JSON_VALUE(s.WorkflowJson, '$.rowActions[0].key') = 'cancel';
COMMIT; */

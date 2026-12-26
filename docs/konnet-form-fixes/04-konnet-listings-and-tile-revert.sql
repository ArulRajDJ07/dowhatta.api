/* Undo of 03-konnet-listings-and-tile.sql (draft rows only; publish afterwards). Idempotent. Run by hand. */
SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
DECLARE @ProductId int = (SELECT Id FROM dbo.Product WHERE Code = 'KONNET' AND IsDeleted = 0);
IF @ProductId IS NULL THROW 50001, 'No live product with code KONNET', 1;
DECLARE @Now datetimeoffset = SYSDATETIMEOFFSET();
BEGIN TRAN;

UPDATE p SET p.WorkflowJson = NULLIF(JSON_MODIFY(JSON_MODIFY(p.WorkflowJson, '$.events."OnFieldChange_ApartmentId"', NULL), '$.events."OnFieldChange_EnableEntireWeek"', NULL), N'{"events":{}}'), p.ModifiedAt = @Now
FROM dbo.FeaturePage p JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId AND f.ProductId = @ProductId AND f.IsDeleted = 0
WHERE p.IsDeleted = 0 AND p.Slug = 'availability' AND ISJSON(p.WorkflowJson) = 1
  AND (JSON_QUERY(p.WorkflowJson, '$.events."OnFieldChange_ApartmentId"') IS NOT NULL OR JSON_QUERY(p.WorkflowJson, '$.events."OnFieldChange_EnableEntireWeek"') IS NOT NULL);
PRINT CONCAT('availability workflow restored: ', @@ROWCOUNT);

UPDATE fd SET fd.FieldName = N'Apartment partners', fd.EntityFieldName = 'ApartmentPartnerCount', fd.ModifiedAt = @Now
FROM dbo.PageField fd
JOIN dbo.PageSection s ON s.Id = fd.PageSectionId AND s.IsDeleted = 0 AND s.PageTitle = 'Partner counts'
JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId AND p.IsDeleted = 0 AND p.Slug = 'admin/dashboard'
JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId AND f.ProductId = @ProductId AND f.IsDeleted = 0
WHERE fd.IsDeleted = 0 AND fd.EntityFieldName = 'ApartmentCount' AND fd.FieldName = N'Apartments';
PRINT CONCAT('dashboard tile back to Apartment partners: ', @@ROWCOUNT);
COMMIT;

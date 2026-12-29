/* Undo of 01-konnet-add-field-partner-steps.sql (Konnet only, run by hand). Puts the page back to the one docs/admin-partners/01 leaves:
   address, city and PIN code and the photo back in Personal, the Address and Photo sections removed (soft delete), the old section
   order (Personal 1, Vehicle 2, Documents 3, Bank 4, Emergency contact 5) and no "form" key in the page workflow. */
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;
DECLARE @ProductId int = (SELECT Id FROM dbo.Product WHERE Code = 'KONNET' AND IsDeleted = 0);
IF @ProductId IS NULL THROW 50001, 'No live product with code KONNET', 1;
DECLARE @Now datetimeoffset = SYSDATETIMEOFFSET();
DECLARE @Add int = (SELECT TOP 1 p.Id FROM dbo.FeaturePage p JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId
                    WHERE f.ProductId = @ProductId AND p.Slug = 'field-partners/add' AND p.IsDeleted = 0 ORDER BY p.Id);
IF @Add IS NULL THROW 50002, 'The Add Field Partner page is missing', 1;
DECLARE @Personal int = (SELECT TOP 1 Id FROM dbo.PageSection WHERE FeaturePageId = @Add AND PageTitle = 'Personal' AND IsDeleted = 0 ORDER BY Id);
IF @Personal IS NULL THROW 50003, 'The Personal section is missing', 1;

BEGIN TRAN;
UPDATE fd SET fd.PageSectionId = @Personal, fd.ModifiedAt = @Now
FROM dbo.PageField fd JOIN dbo.PageSection s ON s.Id = fd.PageSectionId
WHERE s.FeaturePageId = @Add AND s.PageTitle IN ('Address', 'Photo') AND s.IsDeleted = 0 AND fd.IsDeleted = 0;
UPDATE dbo.PageSection SET IsDeleted = 1, ModifiedAt = @Now WHERE FeaturePageId = @Add AND PageTitle IN ('Address', 'Photo') AND IsDeleted = 0;
UPDATE dbo.PageSection SET DisplayOrder = CASE PageTitle WHEN 'Personal' THEN 1 WHEN 'Vehicle' THEN 2 WHEN 'Documents' THEN 3 WHEN 'Bank' THEN 4 ELSE 5 END, ModifiedAt = @Now
WHERE FeaturePageId = @Add AND IsDeleted = 0 AND PageTitle IN ('Personal', 'Vehicle', 'Documents', 'Bank', 'Emergency contact');
UPDATE dbo.FeaturePage SET WorkflowJson = JSON_MODIFY(WorkflowJson, '$.form', NULL), ModifiedAt = @Now
WHERE Id = @Add AND ISJSON(WorkflowJson) = 1 AND JSON_QUERY(WorkflowJson, '$.form') IS NOT NULL;
COMMIT;

/* Undo 01-add-apartment-draft.sql (PlatformDB). Removes the two notice fields and the draft data source it added
   (only where the section's WorkflowJson is exactly the one 01 wrote). Published snapshots are not touched: republish. */
SET XACT_ABORT ON;
SET NOCOUNT ON;

DECLARE @ProductId int = (SELECT Id FROM dbo.Product WHERE Code = 'KONNET' AND IsDeleted = 0);
IF @ProductId IS NULL THROW 50001, 'No live product with code KONNET', 1;
DECLARE @Now datetimeoffset = SYSDATETIMEOFFSET();
DECLARE @PageId int = (SELECT pg.Id FROM dbo.FeaturePage pg JOIN dbo.ProductFeature f ON f.Id = pg.ProductFeatureId
                       WHERE pg.Slug = 'apartments/add' AND pg.IsDeleted = 0 AND f.ProductId = @ProductId AND f.IsDeleted = 0);
IF @PageId IS NULL THROW 50003, 'Page apartments/add is missing', 1;

BEGIN TRAN;
DELETE fd FROM dbo.PageField fd JOIN dbo.PageSection s ON s.Id = fd.PageSectionId
WHERE s.FeaturePageId = @PageId AND fd.EntityFieldName IN ('ProfileNotice', 'FinishProfile');

DECLARE @Json nvarchar(max) = N'{"events":{"OnLoad":[{"action":"callApi","url":"/api/product/apartments/new","httpMethod":"GET","bindAs":"object"}]}}';
UPDATE dbo.PageSection SET WorkflowJson = NULL, ModifiedAt = @Now
WHERE FeaturePageId = @PageId AND PageTitle IN ('Basic info', 'Contact') AND WorkflowJson = @Json;
COMMIT;

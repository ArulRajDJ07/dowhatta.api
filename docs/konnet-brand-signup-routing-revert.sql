/* Undo of konnet-brand-signup-routing.sql: removes the Brand Partner rule from onboarding/otp's routeRules,
   restoring the text exactly. Idempotent. Publish Konnet afterwards to make it live. */
SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;

DECLARE @ProductId int = (SELECT Id FROM dbo.Product WHERE Code = 'KONNET' AND IsDeleted = 0);
IF @ProductId IS NULL THROW 50001, 'No live product with code KONNET', 1;
DECLARE @PageId int = (SELECT TOP 1 p.Id FROM dbo.FeaturePage p JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId
                       WHERE f.ProductId = @ProductId AND p.Slug = 'onboarding/otp' AND p.IsDeleted = 0 AND f.IsDeleted = 0 ORDER BY p.Id);
IF @PageId IS NULL THROW 50002, 'Page onboarding/otp not found', 1;

DECLARE @Brand nvarchar(400) = N'{"when":"{{Result.isNewUser}} == true && {{Result.roleKey}} == ''BrandPartner''","route":"brand/register"},';
DECLARE @Json nvarchar(max) = (SELECT WorkflowJson FROM dbo.FeaturePage WHERE Id = @PageId);
IF CHARINDEX(@Brand, @Json) = 0 BEGIN PRINT 'Nothing to undo.'; RETURN; END;

BEGIN TRAN;
UPDATE dbo.FeaturePage SET WorkflowJson = REPLACE(@Json, @Brand, N''), ModifiedAt = SYSDATETIMEOFFSET() WHERE Id = @PageId;
IF (SELECT ISJSON(WorkflowJson) FROM dbo.FeaturePage WHERE Id = @PageId) <> 1 THROW 50005, 'The result is not valid JSON; rolled back', 1;
COMMIT;

SELECT Id, Slug, WorkflowJson FROM dbo.FeaturePage WHERE Id = @PageId;

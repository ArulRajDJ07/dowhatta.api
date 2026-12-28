/* Undo 01-konnet-signup-name.sql: the OTP step goes to onboarding/vehicle again and the name page is switched off (IsActive = 0, IsDeleted = 1:
   a soft delete of the page, its section and its field, which only this script made). Names already saved on partners are not touched. Publish Konnet after. */
SET XACT_ABORT ON;
SET NOCOUNT ON;
DECLARE @ProductId int = (SELECT Id FROM dbo.Product WHERE Code = 'KONNET' AND IsDeleted = 0);
DECLARE @Now datetimeoffset = SYSDATETIMEOFFSET();
BEGIN TRAN;
UPDATE p SET p.WorkflowJson = JSON_MODIFY(p.WorkflowJson, '$.routeRules[0].route', 'onboarding/vehicle'), p.ModifiedAt = @Now
FROM dbo.FeaturePage p JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId AND f.ProductId = @ProductId
WHERE p.Slug = 'onboarding/otp' AND p.IsDeleted = 0 AND ISJSON(p.WorkflowJson) = 1
  AND JSON_VALUE(p.WorkflowJson, '$.routeRules[0].route') = 'onboarding/name';
UPDATE fd SET fd.IsActive = 0, fd.IsDeleted = 1, fd.ModifiedAt = @Now
FROM dbo.PageField fd JOIN dbo.PageSection s ON s.Id = fd.PageSectionId JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId
JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId AND f.ProductId = @ProductId WHERE p.Slug = 'onboarding/name';
UPDATE s SET s.IsActive = 0, s.IsDeleted = 1, s.ModifiedAt = @Now
FROM dbo.PageSection s JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId AND f.ProductId = @ProductId WHERE p.Slug = 'onboarding/name';
UPDATE p SET p.IsActive = 0, p.IsDeleted = 1, p.ModifiedAt = @Now
FROM dbo.FeaturePage p JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId AND f.ProductId = @ProductId WHERE p.Slug = 'onboarding/name';
COMMIT;

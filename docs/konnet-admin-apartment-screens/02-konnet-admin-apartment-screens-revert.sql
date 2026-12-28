/* Undoes 01-konnet-admin-apartment-screens.sql. The rows it added are soft deleted and made inactive (the way the other
   Konnet reverts work), except the Admin role access rows, which are deleted (see below). The two partner buttons are taken out of the partner list's rowActions, and the
   Type column is soft deleted. Safe to run twice. Publish again afterwards to remove the screens from the app. */
SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
DECLARE @ProductId int = (SELECT Id FROM dbo.Product WHERE Code = 'KONNET' AND IsDeleted = 0);
IF @ProductId IS NULL THROW 50001, 'No live product with code KONNET', 1;
DECLARE @Now datetimeoffset = SYSDATETIMEOFFSET();
DECLARE @Features TABLE (Id int);
INSERT @Features SELECT Id FROM dbo.ProductFeature WHERE ProductId = @ProductId AND FeatureCode IN ('apartment-changes', 'apartment-approval') AND IsDeleted = 0;

BEGIN TRAN;
UPDATE x SET IsDeleted = 1, IsActive = 0, ModifiedAt = @Now
FROM dbo.PageField x JOIN dbo.PageSection s ON s.Id = x.PageSectionId JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId
WHERE p.ProductFeatureId IN (SELECT Id FROM @Features) AND x.IsDeleted = 0;
UPDATE s SET IsDeleted = 1, IsActive = 0, ModifiedAt = @Now
FROM dbo.PageSection s JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId WHERE p.ProductFeatureId IN (SELECT Id FROM @Features) AND s.IsDeleted = 0;
UPDATE dbo.ProductNavigation SET IsDeleted = 1, IsActive = 0, ModifiedAt = @Now WHERE ProductFeatureId IN (SELECT Id FROM @Features) AND IsDeleted = 0;
UPDATE dbo.FeaturePage SET IsDeleted = 1, IsActive = 0, ModifiedAt = @Now WHERE ProductFeatureId IN (SELECT Id FROM @Features) AND IsDeleted = 0;
UPDATE dbo.ProductFeature SET IsDeleted = 1, IsActive = 0, ModifiedAt = @Now WHERE Id IN (SELECT Id FROM @Features);
/* Role access rows have no soft delete column, and one that points at a deleted feature makes the publish check fail (ROLE_FEATURE_INVALID).
   So the access rows this script added, and only those (rows of the two features above), are deleted. This is the only delete here. */
DELETE a FROM dbo.ProductRoleAccess a
WHERE a.ProductFeatureId IN (SELECT Id FROM dbo.ProductFeature WHERE ProductId = @ProductId AND FeatureCode IN ('apartment-changes', 'apartment-approval'));

UPDATE x SET IsDeleted = 1, IsActive = 0, ModifiedAt = @Now
FROM dbo.PageField x JOIN dbo.PageSection s ON s.Id = x.PageSectionId JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId
WHERE p.Slug = 'admin/dashboard' AND x.EntityFieldName = 'ApartmentChangesTile' AND x.IsDeleted = 0;

DECLARE @PartnerSection int = (SELECT TOP 1 s.Id FROM dbo.PageSection s JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId
                               WHERE f.ProductId = @ProductId AND s.IsDeleted = 0 AND s.WorkflowJson LIKE '%/api/product/konnet/partners"%' AND s.WorkflowJson LIKE '%"bindAs":"list"%' ORDER BY s.Id);
IF @PartnerSection IS NOT NULL
BEGIN
    UPDATE dbo.PageField SET IsDeleted = 1, IsActive = 0, ModifiedAt = @Now WHERE PageSectionId = @PartnerSection AND EntityFieldName = 'partnerType' AND IsDeleted = 0;
    DECLARE @Wf nvarchar(max) = (SELECT WorkflowJson FROM dbo.PageSection WHERE Id = @PartnerSection);
    IF @Wf LIKE N'%"key":"make-trusted"%' OR @Wf LIKE N'%"key":"make-standard"%'
    BEGIN
        DECLARE @Rest nvarchar(max) = (SELECT STRING_AGG(CAST([value] AS nvarchar(max)), ',') FROM OPENJSON(@Wf, '$.rowActions') WHERE JSON_VALUE([value], '$.key') NOT IN ('make-trusted', 'make-standard'));
        SET @Wf = JSON_MODIFY(@Wf, '$.rowActions', CASE WHEN @Rest IS NULL THEN NULL ELSE JSON_QUERY(N'[' + @Rest + N']') END);
        UPDATE dbo.PageSection SET WorkflowJson = @Wf, ModifiedAt = @Now WHERE Id = @PartnerSection;
    END
END
COMMIT;
SELECT 'reverted' AS result, (SELECT COUNT(*) FROM dbo.ProductFeature WHERE ProductId = @ProductId AND FeatureCode IN ('apartment-changes', 'apartment-approval') AND IsDeleted = 0) AS featuresLeft;

/* Read-only. Run before 01-konnet-v5-metadata.sql (PlatformDB) and keep the output.
   Shows what 01 needs and will touch, and lists the leftover ZZ_TEST rows (nothing is deleted). */
SET NOCOUNT ON;
DECLARE @ProductId int = (SELECT Id FROM dbo.Product WHERE Code = 'KONNET' AND IsDeleted = 0);
SELECT @ProductId AS KonnetProductId, Name, LandingRoute, WorkflowJson FROM dbo.Product WHERE Id = @ProductId;

-- Prerequisites: migrations for roles and the feature codes / roles 01 matches on
SELECT MigrationId FROM dbo.__EFMigrationsHistory WHERE MigrationId LIKE '%AddProductRoles' OR MigrationId LIKE '%StudioKonnetReady%';
SELECT Id, FeatureCode, FeatureName, FeatureOrder, IsActive FROM dbo.ProductFeature WHERE ProductId = @ProductId AND IsDeleted = 0 ORDER BY FeatureOrder, Id;
SELECT Id, RoleKey, Name FROM dbo.ProductRole WHERE ProductId = @ProductId AND IsDeleted = 0 ORDER BY DisplayOrder;
SELECT Id, Name, Platform, NavigationType FROM dbo.ProductNavigation WHERE ProductId = @ProductId AND NavigationType = 1 AND IsDeleted = 0;

-- Counts now (v4 was published with 9 features, 21 pages, 36 sections, 127 fields)
SELECT (SELECT COUNT(*) FROM dbo.ProductFeature WHERE ProductId = @ProductId AND IsDeleted = 0) AS Features,
       (SELECT COUNT(*) FROM dbo.FeaturePage pg JOIN dbo.ProductFeature f ON f.Id = pg.ProductFeatureId WHERE f.ProductId = @ProductId AND pg.IsDeleted = 0) AS Pages,
       (SELECT COUNT(*) FROM dbo.PageSection s JOIN dbo.FeaturePage pg ON pg.Id = s.FeaturePageId JOIN dbo.ProductFeature f ON f.Id = pg.ProductFeatureId WHERE f.ProductId = @ProductId AND s.IsDeleted = 0) AS Sections,
       (SELECT COUNT(*) FROM dbo.PageField fd JOIN dbo.PageSection s ON s.Id = fd.PageSectionId JOIN dbo.FeaturePage pg ON pg.Id = s.FeaturePageId JOIN dbo.ProductFeature f ON f.Id = pg.ProductFeatureId WHERE f.ProductId = @ProductId AND fd.IsDeleted = 0) AS Fields;

-- Sections and fields 01 updates: current values
SELECT pg.Slug, s.PageTitle AS Section, s.WorkflowJson
FROM dbo.PageSection s JOIN dbo.FeaturePage pg ON pg.Id = s.FeaturePageId JOIN dbo.ProductFeature f ON f.Id = pg.ProductFeatureId
WHERE f.ProductId = @ProductId AND s.IsDeleted = 0
  AND pg.Slug IN ('tasks','apartments','availability/bookings','brand/dashboard','promote','admin/dashboard');
SELECT pg.Slug, fd.Id AS FieldId, fd.EntityFieldName, fd.FieldType, fd.OptionsJson
FROM dbo.PageField fd JOIN dbo.PageSection s ON s.Id = fd.PageSectionId JOIN dbo.FeaturePage pg ON pg.Id = s.FeaturePageId JOIN dbo.ProductFeature f ON f.Id = pg.ProductFeatureId
WHERE f.ProductId = @ProductId AND fd.IsDeleted = 0
  AND (pg.Slug LIKE 'onboarding/%' OR (fd.FieldType IN (20,21,22,23,24,26) AND fd.OptionsJson IS NULL));
SELECT pg.Slug, pg.SaveConfigJson, pg.WorkflowJson
FROM dbo.FeaturePage pg JOIN dbo.ProductFeature f ON f.Id = pg.ProductFeatureId
WHERE f.ProductId = @ProductId AND pg.IsDeleted = 0 AND pg.Slug LIKE 'onboarding/%';

-- Snapshots and pins
SELECT Id, Version, IsActive, PublishedAt, LEN(PayloadJson) AS PayloadChars FROM dbo.ApplicationContextSnapshot WHERE ProductId = @ProductId ORDER BY Version;
SELECT * FROM dbo.OrganizationSnapshotPin WHERE ProductId = @ProductId;

-- Leftover ZZ_TEST rows (list only; delete nothing without Arul's OK)
SELECT 'Product' AS Tbl, Id, Name AS Label, IsDeleted FROM dbo.Product WHERE Name LIKE 'ZZ[_]TEST%' OR Code LIKE 'ZZ[_]%'
UNION ALL SELECT 'ProductFeature', Id, FeatureName, IsDeleted FROM dbo.ProductFeature WHERE FeatureName LIKE 'ZZ[_]TEST%' OR ProductId IN (SELECT Id FROM dbo.Product WHERE Name LIKE 'ZZ[_]TEST%')
UNION ALL SELECT 'FeaturePage', pg.Id, pg.PageTitle, pg.IsDeleted FROM dbo.FeaturePage pg WHERE pg.PageTitle LIKE 'ZZ[_]TEST%' OR pg.ProductFeatureId IN (SELECT f.Id FROM dbo.ProductFeature f JOIN dbo.Product p ON p.Id = f.ProductId WHERE p.Name LIKE 'ZZ[_]TEST%')
UNION ALL SELECT 'EntityMetaModel', Id, EntityName, CAST(0 AS bit) FROM dbo.EntityMetaModel WHERE EntityName LIKE 'ZZ%' OR ProductId IN (SELECT Id FROM dbo.Product WHERE Name LIKE 'ZZ[_]TEST%');

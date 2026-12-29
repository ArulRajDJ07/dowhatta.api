/* Read-only. Run before 01. Shows what the script needs and what it would add. Changes nothing. */
SET NOCOUNT ON;
DECLARE @ProductId int = (SELECT Id FROM dbo.Product WHERE Code = 'KONNET' AND IsDeleted = 0);
SELECT 'product' AS [check], @ProductId AS id, CASE WHEN @ProductId IS NULL THEN 'MISSING: no live product KONNET' ELSE 'ok' END AS result;
SELECT 'admin role' AS [check], Id, RoleKey, CASE WHEN RoleKey = 'Admin' THEN 'ok' END AS result FROM dbo.ProductRole WHERE ProductId = @ProductId AND RoleKey = 'Admin' AND IsDeleted = 0;
SELECT 'portal Admin category (menus go under it)' AS [check], Id, Name FROM dbo.ProductNavigation WHERE ProductId = @ProductId AND Platform = 2 AND NavigationType = 1 AND Name = 'Admin' AND IsDeleted = 0;
SELECT 'partner list section (gets the Type column and two buttons)' AS [check], s.Id AS sectionId, p.Slug, s.PageTitle
FROM dbo.PageSection s JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId
WHERE f.ProductId = @ProductId AND s.IsDeleted = 0 AND s.WorkflowJson LIKE '%/api/product/konnet/partners"%' AND s.WorkflowJson LIKE '%"bindAs":"list"%';
SELECT 'already there (script would skip)' AS [check], FeatureCode AS code, Id FROM dbo.ProductFeature WHERE ProductId = @ProductId AND FeatureCode IN ('apartment-changes', 'apartment-approval') AND IsDeleted = 0;
SELECT 'routes already used' AS [check], Slug, Id FROM dbo.FeaturePage WHERE Slug IN ('admin/apartment-changes', 'admin/apartment-approval') AND IsDeleted = 0;
SELECT 'migrations the screens need (Product tables)' AS [check],
       (SELECT COUNT(*) FROM dbo.__EFMigrationsHistory WHERE MigrationId LIKE '%AddApartmentChange') AS apartmentChange,
       (SELECT COUNT(*) FROM dbo.__EFMigrationsHistory WHERE MigrationId LIKE '%AddPartnerTypeApartmentApproval') AS partnerTypeApproval;

/* Read-only: what 01-konnet-form-fixes.sql would touch. Keep the output. */
SET NOCOUNT ON;
DECLARE @ProductId int = (SELECT Id FROM dbo.Product WHERE Code = 'KONNET' AND IsDeleted = 0);
SELECT 'field' AS Kind, p.Slug, s.PageTitle, fd.EntityFieldName, fd.FieldType, fd.ValidationRulesJson
FROM dbo.PageField fd JOIN dbo.PageSection s ON s.Id = fd.PageSectionId JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId
JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId AND f.ProductId = @ProductId
WHERE fd.IsDeleted = 0 AND s.IsDeleted = 0 AND p.IsDeleted = 0
  AND ((p.Slug = 'apartments/add' AND fd.EntityFieldName IN ('Pincode','TotalHouseholds','BookingCharges','BookingWindowDays','MaxVisitorsAllowed'))
    OR (p.Slug = 'promote/book' AND fd.EntityFieldName = 'Amount')
    OR (p.Slug = 'promote/post' AND fd.EntityFieldName IN ('BudgetMin','BudgetMax'))
    OR (fd.EntityFieldName = 'Pincode')
    OR (fd.EntityFieldName = 'StartTime' AND p.Slug IN ('admin/tasks','field-partners/{id}')))
UNION ALL
SELECT 'page', p.Slug, NULL, NULL, NULL, p.WorkflowJson
FROM dbo.FeaturePage p JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId AND f.ProductId = @ProductId
WHERE p.IsDeleted = 0 AND p.Slug IN ('tasks/add','apartments/add')
UNION ALL
SELECT 'payloadMap has TotalHouseholds?', p.Slug, NULL, NULL, NULL, CASE WHEN JSON_VALUE(p.SaveConfigJson, '$.payloadMap.TotalHouseholds') IS NULL THEN 'NO: run konnet-add-apartment-payload.sql' ELSE 'yes' END
FROM dbo.FeaturePage p JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId AND f.ProductId = @ProductId
WHERE p.IsDeleted = 0 AND p.Slug = 'apartments/add'
ORDER BY 2, 1;

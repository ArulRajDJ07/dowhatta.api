/* Undo 01-konnet-add-apartment-after-save.sql: removes events and routeRules again; the "form" setting stays. Publish Konnet after. */
SET XACT_ABORT ON;
SET NOCOUNT ON;
UPDATE p SET p.WorkflowJson = JSON_MODIFY(JSON_MODIFY(p.WorkflowJson, '$.events', NULL), '$.routeRules', NULL), p.ModifiedAt = SYSDATETIMEOFFSET()
FROM dbo.FeaturePage p JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId
JOIN dbo.Product pr ON pr.Id = f.ProductId AND pr.Code = 'KONNET' AND pr.IsDeleted = 0
WHERE p.Slug = 'apartments/add' AND p.IsDeleted = 0 AND ISJSON(p.WorkflowJson) = 1;

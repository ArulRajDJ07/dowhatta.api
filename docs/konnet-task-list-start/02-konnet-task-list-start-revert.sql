/* Undo 01-konnet-task-list-start.sql: Start is hidden only on a Completed task again (as konnet-tasks-rules.sql set it). Publish Konnet after. */
SET XACT_ABORT ON;
SET NOCOUNT ON;
DECLARE @ProductId int = (SELECT Id FROM dbo.Product WHERE Code = 'KONNET' AND IsDeleted = 0);
IF @ProductId IS NULL THROW 50001, 'No live product with code KONNET', 1;
UPDATE s SET s.WorkflowJson = JSON_MODIFY(s.WorkflowJson, '$.rowActions[0].hideWhen.status', N'Completed'), s.ModifiedAt = SYSDATETIMEOFFSET()
FROM dbo.PageSection s
JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId AND p.Slug = 'tasks' AND p.IsDeleted = 0
JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId AND f.ProductId = @ProductId AND f.IsDeleted = 0
WHERE s.PageTitle = 'Tasks' AND s.IsDeleted = 0 AND ISJSON(s.WorkflowJson) = 1 AND JSON_VALUE(s.WorkflowJson, '$.rowActions[0].key') = 'start';

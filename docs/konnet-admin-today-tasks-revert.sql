/* Undo of konnet-admin-today-tasks.sql: the panel reads liveLocations again. Publish Konnet afterwards. */
SET NOCOUNT ON;
DECLARE @ProductId int = (SELECT Id FROM dbo.Product WHERE Code = 'KONNET' AND IsDeleted = 0);
IF @ProductId IS NULL THROW 50001, 'No live product with code KONNET', 1;
DECLARE @AdminFeature int = (SELECT Id FROM dbo.ProductFeature WHERE ProductId = @ProductId AND FeatureCode = 'admin-dashboard' AND IsDeleted = 0);
DECLARE @Dashboard int = (SELECT p.Id FROM dbo.FeaturePage p WHERE p.ProductFeatureId = @AdminFeature AND p.Slug = 'admin/dashboard' AND p.IsDeleted = 0);

UPDATE dbo.PageSection
SET WorkflowJson = REPLACE(WorkflowJson, N'"resultPath":"todayTasks"', N'"resultPath":"liveLocations"'), ModifiedAt = SYSDATETIMEOFFSET()
WHERE FeaturePageId = @Dashboard AND PageTitle = 'Today''s tasks' AND IsDeleted = 0 AND WorkflowJson LIKE N'%"resultPath":"todayTasks"%';
SELECT @@ROWCOUNT AS SectionsChanged;

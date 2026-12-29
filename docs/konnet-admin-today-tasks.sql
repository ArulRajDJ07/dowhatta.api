/* Konnet Admin home: the "Today's tasks" panel lists every task of the day (API field todayTasks) instead of only tasks with coordinates (liveLocations).
   Data only (one WorkflowJson text), no schema change. Run on the Platform DB, then publish Konnet. Needs the API that returns todayTasks.
   Undo: konnet-admin-today-tasks-revert.sql. Safe to run twice. */
SET NOCOUNT ON;
DECLARE @ProductId int = (SELECT Id FROM dbo.Product WHERE Code = 'KONNET' AND IsDeleted = 0);
IF @ProductId IS NULL THROW 50001, 'No live product with code KONNET', 1;
DECLARE @AdminFeature int = (SELECT Id FROM dbo.ProductFeature WHERE ProductId = @ProductId AND FeatureCode = 'admin-dashboard' AND IsDeleted = 0);
DECLARE @Dashboard int = (SELECT p.Id FROM dbo.FeaturePage p WHERE p.ProductFeatureId = @AdminFeature AND p.Slug = 'admin/dashboard' AND p.IsDeleted = 0);

UPDATE dbo.PageSection
SET WorkflowJson = REPLACE(WorkflowJson, N'"resultPath":"liveLocations"', N'"resultPath":"todayTasks"'), ModifiedAt = SYSDATETIMEOFFSET()
WHERE FeaturePageId = @Dashboard AND PageTitle = 'Today''s tasks' AND IsDeleted = 0 AND WorkflowJson LIKE N'%"resultPath":"liveLocations"%';
SELECT @@ROWCOUNT AS SectionsChanged;

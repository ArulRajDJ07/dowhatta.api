/* Konnet draft metadata (PlatformDB): the deck's Today / Upcoming / Completed tabs on My Tasks (page "tasks",
   section "Tasks"). Needs the dowhatta.web list tabs ("list.tabs"). Data only, nothing published, idempotent.
   "Today" and "Upcoming" compare ScheduledDate with the web server's date and leave out completed tasks. */
SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;

DECLARE @ProductId int = (SELECT Id FROM dbo.Product WHERE Code = 'KONNET' AND IsDeleted = 0);
IF @ProductId IS NULL THROW 50001, 'No live product with code KONNET', 1;
DECLARE @Tasks int = (SELECT TOP 1 s.Id FROM dbo.PageSection s JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId
                      JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId
                      WHERE f.ProductId = @ProductId AND p.Slug = 'tasks' AND s.PageTitle = 'Tasks' AND s.IsDeleted = 0 AND p.IsDeleted = 0 ORDER BY s.Id);
IF @Tasks IS NULL THROW 50002, 'The My Tasks section is missing', 1;

DECLARE @Tabs nvarchar(max) = N'[{"label":"Today","field":"scheduledDate","date":"today","except":{"status":"Completed"}},{"label":"Upcoming","field":"scheduledDate","date":"upcoming","except":{"status":"Completed"}},{"label":"Completed","field":"status","values":["Completed"]}]';

UPDATE dbo.PageSection
SET WorkflowJson = JSON_MODIFY(ISNULL(WorkflowJson, N'{}'), '$.list.tabs', JSON_QUERY(@Tabs)), ModifiedAt = SYSDATETIMEOFFSET()
WHERE Id = @Tasks AND ISJSON(ISNULL(WorkflowJson, N'{}')) = 1 AND JSON_QUERY(WorkflowJson, '$.list.tabs') IS NULL;

SELECT Id, JSON_QUERY(WorkflowJson, '$.list') AS List FROM dbo.PageSection WHERE Id = @Tasks;

/* Undo:
UPDATE dbo.PageSection SET WorkflowJson = JSON_MODIFY(WorkflowJson, '$.list.tabs', NULL), ModifiedAt = SYSDATETIMEOFFSET()
WHERE Id = (SELECT TOP 1 s.Id FROM dbo.PageSection s JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId JOIN dbo.Product pr ON pr.Id = f.ProductId
            WHERE pr.Code = 'KONNET' AND p.Slug = 'tasks' AND s.PageTitle = 'Tasks' AND s.IsDeleted = 0 AND p.IsDeleted = 0 ORDER BY s.Id);
*/

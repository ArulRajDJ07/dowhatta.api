/* Konnet draft metadata (PlatformDB): the My Tasks list no longer offers Start on a task that has started or is
   checked in (test report #17). The task detail page already hides it (section "Progress").
   Data only, no schema change, draft rows only (publish Konnet after). Idempotent. One UPDATE: it changes only
   rowActions[0].hideWhen.status of the section "Tasks" on page "tasks", and only when that action is "start"; tabs,
   Mark done and every other rule stay as they are. Does nothing if the section is missing.
   Undo: 02-konnet-task-list-start-revert.sql. */
SET XACT_ABORT ON;
SET NOCOUNT ON;
DECLARE @ProductId int = (SELECT Id FROM dbo.Product WHERE Code = 'KONNET' AND IsDeleted = 0);
IF @ProductId IS NULL THROW 50001, 'No live product with code KONNET', 1;

UPDATE s SET s.WorkflowJson = JSON_MODIFY(s.WorkflowJson, '$.rowActions[0].hideWhen.status', JSON_QUERY(N'["In Progress","Check-in","Completed"]')), s.ModifiedAt = SYSDATETIMEOFFSET()
FROM dbo.PageSection s
JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId AND p.Slug = 'tasks' AND p.IsDeleted = 0
JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId AND f.ProductId = @ProductId AND f.IsDeleted = 0
WHERE s.PageTitle = 'Tasks' AND s.IsDeleted = 0 AND ISJSON(s.WorkflowJson) = 1
  AND JSON_VALUE(s.WorkflowJson, '$.rowActions[0].key') = 'start'
  AND ISNULL(JSON_QUERY(s.WorkflowJson, '$.rowActions[0].hideWhen.status'), N'') <> N'["In Progress","Check-in","Completed"]';

SELECT s.Id, JSON_QUERY(s.WorkflowJson, '$.rowActions[0].hideWhen') AS StartHiddenWhen
FROM dbo.PageSection s JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId AND p.Slug = 'tasks' AND p.IsDeleted = 0
WHERE s.PageTitle = 'Tasks' AND s.IsDeleted = 0;

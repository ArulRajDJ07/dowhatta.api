/* Konnet draft metadata (PlatformDB): fix for konnet-home-cards-2.sql on a database that already ran it. Navigate on "Up next" opens the map on the
   API's mapQuery (the coordinates, else the address), so it also shows for a task with no coordinates. Draft rows only, idempotent, one transaction,
   NOT run anywhere. Needs the Product API of this change. Publish Konnet afterwards. (The calendar's duplicate "Free" is fixed in the API, no metadata.)
   Undo: the commented block at the end. */
SET XACT_ABORT ON;
SET NOCOUNT ON;
DECLARE @Now datetimeoffset = SYSDATETIMEOFFSET();
BEGIN TRAN;
UPDATE s SET s.WorkflowJson = REPLACE(s.WorkflowJson, N'destination={{Row.latitude}},{{Row.longitude}}', N'destination={{Row.mapQuery}}'), s.ModifiedAt = @Now
FROM dbo.PageSection s JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId JOIN dbo.Product pr ON pr.Id = f.ProductId
WHERE pr.Code = 'KONNET' AND p.Slug = 'home/field-partner' AND s.PageTitle = N'Up next' AND s.IsDeleted = 0 AND s.WorkflowJson LIKE N'%destination={{Row.latitude}}%';
COMMIT;
SELECT s.PageTitle, CASE WHEN s.WorkflowJson LIKE N'%{{Row.mapQuery}}%' THEN 'uses mapQuery' ELSE 'unchanged' END AS Navigate
FROM dbo.PageSection s JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId WHERE p.Slug = 'home/field-partner' AND s.PageTitle = N'Up next' AND s.IsDeleted = 0;
/* Undo: UPDATE s SET s.WorkflowJson = REPLACE(s.WorkflowJson, N'destination={{Row.mapQuery}}', N'destination={{Row.latitude}},{{Row.longitude}}') FROM dbo.PageSection s
   JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId WHERE p.Slug = 'home/field-partner' AND s.PageTitle = N'Up next' AND s.IsDeleted = 0; */

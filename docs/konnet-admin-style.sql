/* Konnet draft metadata (PlatformDB): the Admin screens' look as on the deck. Runs after konnet-admin-screens.sql.
   Data only, idempotent, one transaction; nothing published. Needs the web's section layout option
   ("section": {"cssClass", "width", "rows"} in a section's workflowJson); a web without it ignores these keys.
   - Every Admin section gets the class "konnet-admin" (Konnet's CSS: tinted page, white cards, deck type sizes).
   - Partner tiles: class "konnet-stat-tiles", the count alone as the tile's note (drawn large), last tile "Today's Tasks".
   - Approve Partners: compact rows (class "konnet-approve-rows"), no search box; on desktop the left half, two rows tall.
   - Field partner activity: a light card with the numbers and a thin bar (plain card, class "konnet-activity"), right half.
   - Today's tasks: right half, under the activity card.
   Undo at the end. */
SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;

DECLARE @ProductId int = (SELECT Id FROM dbo.Product WHERE Code = 'KONNET' AND IsDeleted = 0);
DECLARE @AdminFeature int = (SELECT Id FROM dbo.ProductFeature WHERE ProductId = @ProductId AND FeatureCode = 'admin-dashboard' AND IsDeleted = 0);
DECLARE @Dashboard int = (SELECT Id FROM dbo.FeaturePage WHERE ProductFeatureId = @AdminFeature AND Slug = 'admin/dashboard' AND IsDeleted = 0);
IF @Dashboard IS NULL THROW 50001, 'Run konnet-admin-screens.sql first', 1;
DECLARE @Now datetimeoffset = SYSDATETIMEOFFSET();

DECLARE @Welcome int  = (SELECT Id FROM dbo.PageSection WHERE FeaturePageId = @Dashboard AND PageTitle = 'Welcome' AND IsDeleted = 0),
        @Tiles int    = (SELECT Id FROM dbo.PageSection WHERE FeaturePageId = @Dashboard AND PageTitle = 'Partners' AND LayoutTemplate = 7 AND IsDeleted = 0),
        @Approve int  = (SELECT Id FROM dbo.PageSection WHERE FeaturePageId = @Dashboard AND PageTitle = 'Approve Partners' AND IsDeleted = 0),
        @Progress int = (SELECT Id FROM dbo.PageSection WHERE FeaturePageId = @Dashboard AND EntityName = 'TaskProgress' AND IsDeleted = 0),
        @Activity int = (SELECT Id FROM dbo.PageSection WHERE FeaturePageId = @Dashboard AND WorkflowJson LIKE '%liveLocations%' AND IsDeleted = 0);
IF @Welcome IS NULL OR @Tiles IS NULL OR @Approve IS NULL OR @Progress IS NULL OR @Activity IS NULL THROW 50002, 'An Admin dashboard section is missing', 1;

/* The layout each section gets. */
DECLARE @L TABLE (SectionId int, Layout nvarchar(200));
INSERT @L VALUES (@Welcome,  N'{"cssClass":"konnet-admin"}'),
                 (@Tiles,    N'{"cssClass":"konnet-admin konnet-stat-tiles"}'),
                 (@Approve,  N'{"cssClass":"konnet-admin konnet-panel konnet-approve-rows","width":"half","rows":2}'),
                 (@Progress, N'{"cssClass":"konnet-admin konnet-activity","width":"half"}'),
                 (@Activity, N'{"cssClass":"konnet-admin konnet-panel","width":"half"}');
/* The other Admin pages' sections: All Tasks, Apartments, Approvals and Field Partners. */
INSERT @L SELECT s.Id, N'{"cssClass":"konnet-admin"}'
FROM dbo.PageSection s JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId
WHERE f.ProductId = @ProductId AND p.Slug IN ('admin/tasks', 'admin/apartments', 'admin/approvals', 'field-partners') AND s.IsDeleted = 0 AND p.IsDeleted = 0;

BEGIN TRAN;
UPDATE s SET WorkflowJson = JSON_MODIFY(CASE WHEN ISJSON(s.WorkflowJson) = 1 THEN s.WorkflowJson ELSE N'{}' END, '$.section', JSON_QUERY(l.Layout)), ModifiedAt = @Now
FROM dbo.PageSection s JOIN @L l ON l.SectionId = s.Id
WHERE ISNULL(JSON_QUERY(s.WorkflowJson, '$.section'), N'') <> l.Layout;

/* Approve Partners: no search box (a short list). */
UPDATE dbo.PageSection SET WorkflowJson = JSON_MODIFY(WorkflowJson, '$.list.search', CAST(0 AS bit)), ModifiedAt = @Now
WHERE Id = @Approve AND ISNULL(JSON_VALUE(WorkflowJson, '$.list.search'), '') <> 'false';

/* Activity: a plain card (numbers and a thin bar) in place of the dark highlight. */
UPDATE dbo.PageSection SET LayoutTemplate = NULL, ModifiedAt = @Now WHERE Id = @Progress AND LayoutTemplate = 6;
UPDATE dbo.PageField SET FieldName = 'Done today', ModifiedAt = @Now WHERE PageSectionId = @Progress AND EntityFieldName = 'Completed' AND FieldName = 'Completed';
UPDATE dbo.PageField SET FieldName = 'Tasks today', ModifiedAt = @Now WHERE PageSectionId = @Progress AND EntityFieldName = 'Total' AND FieldName = 'Tasks';

/* Tiles: the count alone (drawn large); the last tile names what it counts. */
UPDATE dbo.PageField SET Tooltip = v.Note, FieldName = v.Label, ModifiedAt = @Now
FROM dbo.PageField f JOIN (VALUES ('FieldPartnersTile', 'Field Partners', '{counts.fieldPartnerCount}'),
                                  ('ApartmentsTile', 'Apartment Partners', '{counts.apartmentPartnerCount}'),
                                  ('BrandsTile', 'Brand Partners', '{counts.brandPartnerCount}'),
                                  ('TasksTile', 'Today''s Tasks', '{todayProgress.total}')) v(E, Label, Note) ON v.E = f.EntityFieldName
WHERE f.PageSectionId = @Tiles AND (ISNULL(f.Tooltip, '') <> v.Note OR f.FieldName <> v.Label);
COMMIT;

SELECT s.Id, s.PageTitle, s.LayoutTemplate, JSON_QUERY(s.WorkflowJson, '$.section') AS layout FROM dbo.PageSection s JOIN @L l ON l.SectionId = s.Id;

/* Undo (runs on its own; then publish and pin a new version):
DECLARE @ProductId int = (SELECT Id FROM dbo.Product WHERE Code = 'KONNET' AND IsDeleted = 0);
DECLARE @Dashboard int = (SELECT p.Id FROM dbo.FeaturePage p JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId
                          WHERE f.ProductId = @ProductId AND f.FeatureCode = 'admin-dashboard' AND p.Slug = 'admin/dashboard' AND p.IsDeleted = 0);
DECLARE @Tiles int = (SELECT Id FROM dbo.PageSection WHERE FeaturePageId = @Dashboard AND PageTitle = 'Partners' AND LayoutTemplate = 7 AND IsDeleted = 0);
DECLARE @Progress int = (SELECT Id FROM dbo.PageSection WHERE FeaturePageId = @Dashboard AND EntityName = 'TaskProgress' AND IsDeleted = 0);
BEGIN TRAN;
UPDATE s SET WorkflowJson = JSON_MODIFY(s.WorkflowJson, '$.section', NULL), ModifiedAt = SYSDATETIMEOFFSET()
FROM dbo.PageSection s JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId
WHERE f.ProductId = @ProductId AND ISJSON(s.WorkflowJson) = 1 AND JSON_VALUE(s.WorkflowJson, '$.section.cssClass') LIKE 'konnet-admin%';
UPDATE dbo.PageSection SET WorkflowJson = JSON_MODIFY(WorkflowJson, '$.list.search', CAST(1 AS bit))
WHERE FeaturePageId = @Dashboard AND PageTitle = 'Approve Partners' AND JSON_VALUE(WorkflowJson, '$.list.search') = 'false';
UPDATE dbo.PageSection SET LayoutTemplate = 6 WHERE Id = @Progress AND LayoutTemplate IS NULL;
UPDATE dbo.PageField SET FieldName = 'Completed' WHERE PageSectionId = @Progress AND EntityFieldName = 'Completed';
UPDATE dbo.PageField SET FieldName = 'Tasks' WHERE PageSectionId = @Progress AND EntityFieldName = 'Total';
UPDATE f SET Tooltip = v.Note, FieldName = v.Label
FROM dbo.PageField f JOIN (VALUES ('FieldPartnersTile', 'Field Partners', '{counts.fieldPartnerCount} partners'),
                                  ('ApartmentsTile', 'Apartment Partners', '{counts.apartmentPartnerCount} partners'),
                                  ('BrandsTile', 'Brand Partners', '{counts.brandPartnerCount} brands'),
                                  ('TasksTile', 'All Tasks', '{todayProgress.total} today')) v(E, Label, Note) ON v.E = f.EntityFieldName
WHERE f.PageSectionId = @Tiles;
COMMIT;
*/

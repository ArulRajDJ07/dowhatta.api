/* Konnet draft metadata (PlatformDB): the Field Partner home (home/field-partner) laid out like the Konnet design
   (Arul's deck, "Login & Dashboard"), with the web's generic section types (layoutTemplate):
     5 Greeting   "Hi, <name>" with the role under it, in place of the page title
     6 Highlight  today's progress as "6 / 10 Tasks" with a progress ring
     7 Tiles      the quick actions as icon tiles
     8 Cards      the next task on one card, and each of today's tasks on its own card with a coloured status badge
   Everything shown comes from the home endpoint (GET /api/product/konnet/home/field-partner): profile.fullName,
   todayProgress, nextTask, myTasks. The layout follows the old hand-built Konnet home; the look is the deck's. Konnet's colours and fonts are in the web's Konnet project, not here.
   Draft rows only: nothing is published. Idempotent (sections matched by page slug and title, fields by entity field
   name). One transaction. Needs the web version with layoutTemplate 5-8; an older web draws these sections as cards.
   Run with sqlcmd -f 65001 (UTF-8). Undo: the block at the end, commented out. */
SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;

DECLARE @ProductId int = (SELECT Id FROM dbo.Product WHERE Code = 'KONNET' AND IsDeleted = 0);
IF @ProductId IS NULL THROW 50001, 'No live product with code KONNET', 1;
DECLARE @Now datetimeoffset = SYSDATETIMEOFFSET();
DECLARE @PageId int = (SELECT TOP 1 p.Id FROM dbo.FeaturePage p JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId
                       WHERE f.ProductId = @ProductId AND f.IsDeleted = 0 AND p.IsDeleted = 0 AND p.Slug = 'home/field-partner');
IF @PageId IS NULL THROW 50002, 'Page home/field-partner not found (run docs/konnet/v5/01-konnet-v5-metadata.sql first)', 1;
DECLARE @Home nvarchar(200) = N'/api/product/konnet/home/field-partner';
-- The task lists are found by the home property they show (titles compare without case, and this script renames one).
DECLARE @Tasks int = (SELECT TOP 1 Id FROM dbo.PageSection WHERE FeaturePageId = @PageId AND IsDeleted = 0 AND WorkflowJson LIKE N'%"resultPath":"myTasks"%' ORDER BY Id);
DECLARE @Later int = (SELECT TOP 1 Id FROM dbo.PageSection WHERE FeaturePageId = @PageId AND IsDeleted = 0 AND WorkflowJson LIKE N'%"resultPath":"upcomingTasks"%' ORDER BY Id);
IF @Tasks IS NULL OR (SELECT COUNT(*) FROM dbo.PageSection WHERE FeaturePageId = @PageId AND IsDeleted = 0
      AND PageTitle IN (N'Today''s progress', N'Quick actions')) <> 2
  THROW 50003, 'A home section (Today''s progress, My tasks, Quick actions) is missing', 1;

BEGIN TRAN;

/* 1. Greeting: a new first section bound to the home's profile. The placeholder shows until a name is known. */
IF NOT EXISTS (SELECT 1 FROM dbo.PageSection WHERE FeaturePageId = @PageId AND PageTitle = N'Welcome' AND IsDeleted = 0)
  INSERT dbo.PageSection (FeaturePageId, PageTitle, EntityName, Description, DisplayOrder, IsVisible, LayoutTemplate, IsPublic, IsActive, IsDeleted, CreatedAt, WorkflowJson)
  VALUES (@PageId, N'Welcome', N'FieldPartner', N'Field Partner', 0, 1, 5, 0, 1, 0, @Now,
          N'{"events":{"OnLoad":[{"action":"callApi","url":"' + @Home + N'","httpMethod":"GET","resultPath":"profile","bindAs":"object"}]}}');
DECLARE @Welcome int = (SELECT Id FROM dbo.PageSection WHERE FeaturePageId = @PageId AND PageTitle = N'Welcome' AND IsDeleted = 0);
IF NOT EXISTS (SELECT 1 FROM dbo.PageField WHERE PageSectionId = @Welcome AND EntityFieldName = N'FullName' AND IsDeleted = 0)
  INSERT dbo.PageField (PageSectionId, FieldName, FieldType, EntityFieldName, Placeholder, DisplayOrder, IsRequired, IsVisible, IsReadOnly, Row, Width, IsActive, IsDeleted, CreatedAt)
  VALUES (@Welcome, N'Hi,', 2, N'FullName', N'there', 1, 0, 1, 1, 1, 12, 1, 0, @Now);
UPDATE dbo.PageSection SET Description = N'Field Partner', DisplayOrder = 0, LayoutTemplate = 5, IsVisible = 1, ModifiedAt = @Now WHERE Id = @Welcome;

/* 2. Today's progress as a Highlight: "Completed / Tasks" and the ring. */
DECLARE @Progress int = (SELECT Id FROM dbo.PageSection WHERE FeaturePageId = @PageId AND PageTitle = N'Today''s progress' AND IsDeleted = 0);
UPDATE dbo.PageSection SET DisplayOrder = 1, LayoutTemplate = 6, IsVisible = 1, ModifiedAt = @Now WHERE Id = @Progress;
UPDATE dbo.PageField SET FieldName = N'Tasks', ModifiedAt = @Now WHERE PageSectionId = @Progress AND EntityFieldName = N'Total' AND IsDeleted = 0;

/* 3. Quick actions as Tiles. The placeholder names each tile's icon. Profile has no page yet, so its tile is shown
      disabled (no route) until one is added. */
DECLARE @Actions int = (SELECT Id FROM dbo.PageSection WHERE FeaturePageId = @PageId AND PageTitle = N'Quick actions' AND IsDeleted = 0);
UPDATE dbo.PageSection SET DisplayOrder = 2, LayoutTemplate = 7, IsVisible = 1, ModifiedAt = @Now WHERE Id = @Actions;
DECLARE @tiles TABLE (EntityFieldName nvarchar(256), FieldName nvarchar(256), Route nvarchar(256) NULL, Icon nvarchar(100), DisplayOrder int, Row int);
INSERT @tiles VALUES
 (N'AllTasks',     N'My Tasks',      N'tasks',          N'fas fa-clipboard-list', 1, 1),
 (N'MyApartments', N'My Apartments', N'apartments',     N'fas fa-building',       2, 1),
 (N'AddApartment', N'Add Apartment', N'apartments/add', N'fas fa-city',           3, 2),
 (N'Profile',      N'Profile',       NULL,              N'fas fa-user-circle',    4, 2);
INSERT dbo.PageField (PageSectionId, FieldName, FieldType, EntityFieldName, Value, Placeholder, DisplayOrder, IsRequired, IsVisible, IsReadOnly, Row, Width, IsActive, IsDeleted, CreatedAt)
SELECT @Actions, t.FieldName, 60, t.EntityFieldName, t.Route, t.Icon, t.DisplayOrder, 0, 1, 1, t.Row, 6, 1, 0, @Now
FROM @tiles t
WHERE NOT EXISTS (SELECT 1 FROM dbo.PageField x WHERE x.PageSectionId = @Actions AND x.EntityFieldName = t.EntityFieldName AND x.IsDeleted = 0);
UPDATE fd SET fd.FieldName = t.FieldName, fd.Value = t.Route, fd.Placeholder = t.Icon, fd.DisplayOrder = t.DisplayOrder, fd.Row = t.Row, fd.Width = 6,
              fd.IsVisible = 1, fd.ModifiedAt = @Now
FROM dbo.PageField fd JOIN @tiles t ON t.EntityFieldName = fd.EntityFieldName
WHERE fd.PageSectionId = @Actions AND fd.IsDeleted = 0;

/* 4. Today's tasks as Cards, titled "Upcoming Tasks" as in the design: the place, then the task type and start time,
      and the status as a badge. The status colours are the field's options (style: success, warning, danger, info). */
UPDATE dbo.PageSection SET DisplayOrder = 3, LayoutTemplate = 8, IsVisible = 1, ModifiedAt = @Now WHERE Id = @Tasks;
DECLARE @cols TABLE (EntityFieldName nvarchar(256), FieldName nvarchar(256), FieldType int, DisplayOrder int);
INSERT @cols VALUES (N'Location', N'Place', 2, 1), (N'TaskType', N'Task', 2, 2), (N'StartTime', N'Start', 8, 3), (N'Status', N'Status', 2, 4);
INSERT dbo.PageField (PageSectionId, FieldName, FieldType, EntityFieldName, DisplayOrder, IsRequired, IsVisible, IsReadOnly, Row, Width, IsActive, IsDeleted, CreatedAt)
SELECT @Tasks, c.FieldName, c.FieldType, c.EntityFieldName, c.DisplayOrder, 0, 1, 1, 1, 12, 1, 0, @Now
FROM @cols c
WHERE NOT EXISTS (SELECT 1 FROM dbo.PageField x WHERE x.PageSectionId = @Tasks AND x.EntityFieldName = c.EntityFieldName AND x.IsDeleted = 0);
UPDATE fd SET fd.FieldName = c.FieldName, fd.DisplayOrder = c.DisplayOrder, fd.IsVisible = 1, fd.ModifiedAt = @Now
FROM dbo.PageField fd JOIN @cols c ON c.EntityFieldName = fd.EntityFieldName
WHERE fd.PageSectionId = @Tasks AND fd.IsDeleted = 0;
-- Fields of this section that the design doesn't show (the task title repeats the type).
UPDATE dbo.PageField SET IsVisible = 0, ModifiedAt = @Now
WHERE PageSectionId = @Tasks AND IsDeleted = 0 AND EntityFieldName NOT IN (SELECT EntityFieldName FROM @cols);
UPDATE dbo.PageField
SET OptionsJson = N'[{"Text":"Completed","Value":"Completed","Style":"success"},{"Text":"Check-in","Value":"Check-in","Style":"success"},{"Text":"In Progress","Value":"In Progress","Style":"info"},{"Text":"Pending","Value":"Pending","Style":"warning"}]',
    ModifiedAt = @Now
WHERE PageSectionId = @Tasks AND EntityFieldName = N'Status' AND IsDeleted = 0;
UPDATE dbo.PageSection SET PageTitle = N'Upcoming Tasks', ModifiedAt = @Now WHERE Id = @Tasks;
-- No Refresh button on the home's list, and a "View all" link to the tasks page (list.refresh, list.viewAll); other workflow keys are kept.
UPDATE dbo.PageSection
SET WorkflowJson = CASE WHEN JSON_QUERY(WorkflowJson, '$.list') IS NULL THEN JSON_MODIFY(WorkflowJson, '$.list', JSON_QUERY(N'{"refresh":false,"viewAll":{"label":"View all","route":"tasks"}}'))
                        ELSE JSON_MODIFY(JSON_MODIFY(WorkflowJson, '$.list.viewAll', JSON_QUERY(N'{"label":"View all","route":"tasks"}')), '$.list.refresh', CAST(0 AS bit)) END, ModifiedAt = @Now
WHERE Id = @Tasks AND ISJSON(WorkflowJson) = 1;

/* 4b. Next task as one card (from the old Konnet home): the place, then the task type and start time. */
DECLARE @Next int = (SELECT TOP 1 Id FROM dbo.PageSection WHERE FeaturePageId = @PageId AND IsDeleted = 0 AND WorkflowJson LIKE N'%"resultPath":"nextTask"%' ORDER BY Id);
IF @Next IS NOT NULL
BEGIN
  UPDATE dbo.PageSection SET PageTitle = N'Next Task', DisplayOrder = 2, LayoutTemplate = 8, IsVisible = 1, ModifiedAt = @Now WHERE Id = @Next;
  DECLARE @nextCols TABLE (EntityFieldName nvarchar(256), FieldName nvarchar(256), FieldType int, DisplayOrder int);
  INSERT @nextCols VALUES (N'Location', N'Place', 2, 1), (N'TaskType', N'Task', 2, 2), (N'StartTime', N'Start', 8, 3);
  INSERT dbo.PageField (PageSectionId, FieldName, FieldType, EntityFieldName, DisplayOrder, IsRequired, IsVisible, IsReadOnly, Row, Width, IsActive, IsDeleted, CreatedAt)
  SELECT @Next, c.FieldName, c.FieldType, c.EntityFieldName, c.DisplayOrder, 0, 1, 1, 1, 12, 1, 0, @Now
  FROM @nextCols c
  WHERE NOT EXISTS (SELECT 1 FROM dbo.PageField x WHERE x.PageSectionId = @Next AND x.EntityFieldName = c.EntityFieldName AND x.IsDeleted = 0);
  UPDATE fd SET fd.FieldName = c.FieldName, fd.DisplayOrder = c.DisplayOrder, fd.Row = 1, fd.IsVisible = 1, fd.ModifiedAt = @Now
  FROM dbo.PageField fd JOIN @nextCols c ON c.EntityFieldName = fd.EntityFieldName
  WHERE fd.PageSectionId = @Next AND fd.IsDeleted = 0;
  UPDATE dbo.PageField SET IsVisible = 0, ModifiedAt = @Now
  WHERE PageSectionId = @Next AND IsDeleted = 0 AND EntityFieldName NOT IN (SELECT EntityFieldName FROM @nextCols);
  UPDATE dbo.PageSection SET DisplayOrder = 3, ModifiedAt = @Now WHERE Id = @Actions;
  UPDATE dbo.PageSection SET DisplayOrder = 4, ModifiedAt = @Now WHERE Id = @Tasks;
  -- A tap opens the task; its Start button is the tasks page's own start action (same request and rule).
  UPDATE dbo.PageSection
  SET WorkflowJson = JSON_MODIFY(JSON_MODIFY(WorkflowJson, '$.events.OnRowClick', JSON_QUERY(N'[{"action":"navigate","route":"tasks/{{Row.id}}"}]')),
                     '$.rowActions', JSON_QUERY(N'[{"key":"start","label":"Start","httpMethod":"PATCH","url":"/api/product/partnertask/{{Row.id}}/status","body":{"status":"In Progress"},"hideWhen":{"status":"In Progress"}}]')),
      ModifiedAt = @Now
  WHERE Id = @Next AND ISJSON(WorkflowJson) = 1;
END

/* 4c. Tile notes from the home's data ("3 today", "2 added"): the tiles section loads the home object, and a tile's
       tooltip is its note with {path} parts filled from it. */
UPDATE dbo.PageSection
SET WorkflowJson = N'{"events":{"OnLoad":[{"action":"callApi","url":"' + @Home + N'","httpMethod":"GET","bindAs":"object"}]}}', ModifiedAt = @Now
WHERE Id = @Actions AND (WorkflowJson IS NULL OR WorkflowJson NOT LIKE N'%callApi%');
UPDATE dbo.PageField SET Tooltip = N'{todayProgress.total} today', ModifiedAt = @Now WHERE PageSectionId = @Actions AND EntityFieldName = N'AllTasks' AND IsDeleted = 0;
UPDATE dbo.PageField SET Tooltip = N'{apartmentsAdded} added', ModifiedAt = @Now WHERE PageSectionId = @Actions AND EntityFieldName = N'MyApartments' AND IsDeleted = 0;

/* 4d. The Start button needs the Field Partner to be allowed to act on this page (as on the tasks page). The home has
       no inputs, so this only turns on its buttons. */
UPDATE a SET a.CanEdit = 1
FROM dbo.ProductRoleAccess a JOIN dbo.ProductRole r ON r.Id = a.ProductRoleId
WHERE a.FeaturePageId = @PageId AND r.RoleKey = N'FieldPartner' AND a.CanEdit = 0;

/* 5. Sections the design's home doesn't have: hidden, not deleted (show them again in Studio). */
UPDATE dbo.PageSection SET IsVisible = 0, ModifiedAt = @Now
WHERE FeaturePageId = @PageId AND IsDeleted = 0 AND Id <> @Tasks
  AND (Id = @Later OR PageTitle = N'My apartments' OR (@Next IS NULL AND PageTitle = N'Next task'));
-- The later-days list keeps its data but gets a title that doesn't clash with "Upcoming Tasks".
UPDATE dbo.PageSection SET PageTitle = N'Later tasks', ModifiedAt = @Now WHERE Id = @Later AND PageTitle <> N'Later tasks';

COMMIT;

SELECT s.DisplayOrder, s.PageTitle, s.LayoutTemplate, s.IsVisible,
       (SELECT COUNT(*) FROM dbo.PageField f WHERE f.PageSectionId = s.Id AND f.IsDeleted = 0 AND f.IsVisible = 1) AS VisibleFields
FROM dbo.PageSection s WHERE s.FeaturePageId = @PageId AND s.IsDeleted = 0 ORDER BY s.IsVisible DESC, s.DisplayOrder;

/* Undo (run by hand): puts the earlier home back.
DECLARE @P int = (SELECT TOP 1 p.Id FROM dbo.FeaturePage p JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId JOIN dbo.Product pr ON pr.Id = f.ProductId
                  WHERE pr.Code = 'KONNET' AND p.Slug = 'home/field-partner' AND p.IsDeleted = 0);
UPDATE dbo.PageSection SET PageTitle = N'My tasks' WHERE FeaturePageId = @P AND WorkflowJson LIKE N'%"resultPath":"myTasks"%' AND IsDeleted = 0;
UPDATE dbo.PageSection SET PageTitle = N'Upcoming tasks' WHERE FeaturePageId = @P AND WorkflowJson LIKE N'%"resultPath":"upcomingTasks"%' AND IsDeleted = 0;
UPDATE dbo.PageSection SET LayoutTemplate = NULL, IsVisible = 1 WHERE FeaturePageId = @P AND IsDeleted = 0;
UPDATE dbo.PageSection SET IsVisible = 0 WHERE FeaturePageId = @P AND PageTitle = N'Welcome' AND IsDeleted = 0;
UPDATE s SET DisplayOrder = v.o FROM dbo.PageSection s JOIN (VALUES (N'Today''s progress',1),(N'Next task',2),(N'My tasks',3),(N'Upcoming tasks',4),(N'My apartments',5),(N'Quick actions',6)) v(t,o) ON v.t = s.PageTitle WHERE s.FeaturePageId = @P AND s.IsDeleted = 0;
UPDATE f SET FieldName = N'Tasks today' FROM dbo.PageField f JOIN dbo.PageSection s ON s.Id = f.PageSectionId WHERE s.FeaturePageId = @P AND s.PageTitle = N'Today''s progress' AND f.EntityFieldName = N'Total';
UPDATE f SET IsVisible = 1 FROM dbo.PageField f JOIN dbo.PageSection s ON s.Id = f.PageSectionId WHERE s.FeaturePageId = @P AND s.PageTitle IN (N'My tasks', N'Next task');
UPDATE f SET IsVisible = 0 FROM dbo.PageField f JOIN dbo.PageSection s ON s.Id = f.PageSectionId WHERE s.FeaturePageId = @P AND f.EntityFieldName IN (N'MyApartments', N'Profile', N'TaskType');
-- Tile notes (4c) and the Field Partner's edit right on this page (4d). Step 4d only turned CanEdit on where it was 0, so this
-- turns it back off for that role on this page only; skip that line if the role had edit on the home before this script.
UPDATE f SET Tooltip = NULL FROM dbo.PageField f JOIN dbo.PageSection s ON s.Id = f.PageSectionId
  WHERE s.FeaturePageId = @P AND s.PageTitle = N'Quick actions' AND f.EntityFieldName IN (N'AllTasks', N'MyApartments') AND f.Tooltip IN (N'{todayProgress.total} today', N'{apartmentsAdded} added');
UPDATE dbo.PageSection SET WorkflowJson = NULL WHERE FeaturePageId = @P AND PageTitle = N'Quick actions' AND IsDeleted = 0 AND WorkflowJson = N'{"events":{"OnLoad":[{"action":"callApi","url":"/api/product/konnet/home/field-partner","httpMethod":"GET","bindAs":"object"}]}}';
UPDATE a SET a.CanEdit = 0 FROM dbo.ProductRoleAccess a JOIN dbo.ProductRole r ON r.Id = a.ProductRoleId WHERE a.FeaturePageId = @P AND r.RoleKey = N'FieldPartner';
*/

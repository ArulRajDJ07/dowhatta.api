/* Konnet draft metadata (PlatformDB): small screen-setting changes that make the screens easier to use.
   Data only, nothing published. Idempotent, one transaction, undo block at the end (run by hand).
   No feature changes what it does or who can use it.

   1. No doubled headings. A section titled the same as its page shows that title twice, one under the other
      (Admin "Apartments", "Event details", "Task details"). Those section titles are cleared, and the page title stays.
   2. Field Partners: the partner list, with its Add Field Partner button, comes first. The Live location card moves
      under it, so the page no longer opens on an empty card. Its empty message says what it is waiting for.
   3. Admin Apartments: the apartment's photo shows on each card, as it already does on the Field Partner's
      My Apartments (the same Photos field, copied). */
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET XACT_ABORT ON;
SET NOCOUNT ON;
DECLARE @Now datetimeoffset = SYSDATETIMEOFFSET();
DECLARE @ProductId int = (SELECT Id FROM dbo.Product WHERE Code = 'KONNET' AND IsDeleted = 0);
IF @ProductId IS NULL THROW 50001, 'No live product with code KONNET', 1;

DECLARE @Page TABLE (Slug nvarchar(200), Id int);
INSERT @Page SELECT p.Slug, p.Id FROM dbo.FeaturePage p JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId
WHERE f.ProductId = @ProductId AND p.IsDeleted = 0 AND f.IsDeleted = 0;

BEGIN TRAN;

/* 1. Clear a section title that repeats its page title (Konnet pages only). */
UPDATE s SET s.PageTitle = NULL, s.ModifiedAt = @Now
FROM dbo.PageSection s JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId JOIN @Page k ON k.Id = p.Id
WHERE s.IsDeleted = 0 AND s.PageTitle = p.PageTitle;
PRINT CONCAT('1. doubled headings cleared: ', @@ROWCOUNT);

/* 2. Field Partners: Partner list first, Live location after it, with a clearer empty message. */
DECLARE @Fp int = (SELECT Id FROM @Page WHERE Slug = 'field-partners');
IF @Fp IS NOT NULL
BEGIN
    DECLARE @ListOrder int = (SELECT MAX(DisplayOrder) FROM dbo.PageSection WHERE FeaturePageId = @Fp AND IsDeleted = 0 AND PageTitle = 'Partner list');
    UPDATE dbo.PageSection
    SET DisplayOrder = ISNULL(@ListOrder, 2) + 1, ModifiedAt = @Now
    WHERE FeaturePageId = @Fp AND IsDeleted = 0 AND PageTitle = 'Live location' AND DisplayOrder <= ISNULL(@ListOrder, 2);
    PRINT CONCAT('2a. live location moved under the partner list: ', @@ROWCOUNT);
    -- Its empty message said 'No field partners yet' (the default), which is wrong while partners are listed above it.
    UPDATE dbo.PageSection
    SET WorkflowJson = JSON_MODIFY(WorkflowJson, '$.list.emptyText', 'No partner is sharing their location right now'), ModifiedAt = @Now
    WHERE FeaturePageId = @Fp AND IsDeleted = 0 AND PageTitle = 'Live location'
      AND ISNULL(JSON_VALUE(WorkflowJson, '$.list.emptyText'), '') <> 'No partner is sharing their location right now';
    PRINT CONCAT('2b. live location empty message: ', @@ROWCOUNT);
END

/* 3. Admin Apartments: a Photos field like the one on My Apartments, so each card shows the apartment's photo. */
DECLARE @AdminApts int = (SELECT TOP 1 s.Id FROM dbo.PageSection s JOIN @Page k ON k.Id = s.FeaturePageId
                          WHERE k.Slug = 'admin/apartments' AND s.IsDeleted = 0 ORDER BY s.DisplayOrder, s.Id);
DECLARE @MinePhotos int = (SELECT TOP 1 f.Id FROM dbo.PageField f JOIN dbo.PageSection s ON s.Id = f.PageSectionId JOIN @Page k ON k.Id = s.FeaturePageId
                           WHERE k.Slug = 'apartments' AND f.IsDeleted = 0 AND s.IsDeleted = 0 AND f.EntityFieldName = 'Photos' ORDER BY f.Id);
IF @AdminApts IS NOT NULL AND @MinePhotos IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM dbo.PageField WHERE PageSectionId = @AdminApts AND EntityFieldName = 'Photos' AND IsDeleted = 0)
BEGIN
    INSERT dbo.PageField (PageSectionId, FieldName, FieldType, Placeholder, EntityFieldName, Tooltip, Value, DisplayOrder, IsRequired, IsVisible, IsReadOnly,
                          Row, Width, CssClass, Style, OptionsJson, ValidationRulesJson, RenderConditionExpression, IsActive, CreatedAt, ModifiedAt, ModifiedBy, IsDeleted)
    SELECT @AdminApts, FieldName, FieldType, Placeholder, EntityFieldName, Tooltip, Value, DisplayOrder, IsRequired, IsVisible, IsReadOnly,
           Row, Width, CssClass, Style, OptionsJson, ValidationRulesJson, RenderConditionExpression, IsActive, @Now, @Now, ModifiedBy, 0
    FROM dbo.PageField WHERE Id = @MinePhotos;
    PRINT CONCAT('3. photos field added to Admin Apartments: ', @@ROWCOUNT);
END

/* 4. Admin Home, Approve Partners: a "View all" link to the Field Partners page (the card shows only two requests). */
UPDATE s SET s.WorkflowJson = JSON_MODIFY(s.WorkflowJson, '$.list.viewAll', JSON_QUERY('{"label":"View all","route":"field-partners"}')), s.ModifiedAt = @Now
FROM dbo.PageSection s JOIN @Page k ON k.Id = s.FeaturePageId
WHERE k.Slug = 'admin/dashboard' AND s.IsDeleted = 0 AND s.PageTitle = 'Approve Partners' AND JSON_QUERY(s.WorkflowJson, '$.list.viewAll') IS NULL;
PRINT CONCAT('4. view-all link on Approve Partners: ', @@ROWCOUNT);

/* 5. Field Partners: the list heading gives way to the page title, so Add Field Partner sits right under it, as on the slide;
      and the day's Field Partner Activity, the same figures as on Home, closes the page. */
UPDATE s SET s.PageTitle = NULL, s.ModifiedAt = @Now
FROM dbo.PageSection s JOIN @Page k ON k.Id = s.FeaturePageId
WHERE k.Slug = 'field-partners' AND s.IsDeleted = 0 AND s.PageTitle = 'Partner list';
PRINT CONCAT('5a. partner list heading cleared: ', @@ROWCOUNT);

DECLARE @HomeActivity int = (SELECT TOP 1 s.Id FROM dbo.PageSection s JOIN @Page k ON k.Id = s.FeaturePageId
                             WHERE k.Slug = 'admin/dashboard' AND s.IsDeleted = 0 AND s.PageTitle = 'Field partner activity' ORDER BY s.Id);
IF @Fp IS NOT NULL AND @HomeActivity IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM dbo.PageSection WHERE FeaturePageId = @Fp AND IsDeleted = 0 AND PageTitle = 'Field partner activity')
BEGIN
    DECLARE @NewSec TABLE (Id int);
    INSERT dbo.PageSection (FeaturePageId, PageTitle, EntityName, Description, DisplayOrder, IsVisible, LayoutTemplate, SaveConfigJson, WorkflowJson, IsPublic, IsActive, CreatedAt, ModifiedAt, ModifiedBy, IsDeleted)
    OUTPUT inserted.Id INTO @NewSec
    SELECT @Fp, PageTitle, EntityName, Description, 10, IsVisible, LayoutTemplate, SaveConfigJson,
           JSON_MODIFY(WorkflowJson, '$.section.width', NULL), IsPublic, IsActive, @Now, @Now, ModifiedBy, 0
    FROM dbo.PageSection WHERE Id = @HomeActivity;
    INSERT dbo.PageField (PageSectionId, FieldName, FieldType, Placeholder, EntityFieldName, Tooltip, Value, DisplayOrder, IsRequired, IsVisible, IsReadOnly,
                          Row, Width, CssClass, Style, OptionsJson, ValidationRulesJson, RenderConditionExpression, IsActive, CreatedAt, ModifiedAt, ModifiedBy, IsDeleted)
    SELECT n.Id, f.FieldName, f.FieldType, f.Placeholder, f.EntityFieldName, f.Tooltip, f.Value, f.DisplayOrder, f.IsRequired, f.IsVisible, f.IsReadOnly,
           f.Row, f.Width, f.CssClass, f.Style, f.OptionsJson, f.ValidationRulesJson, f.RenderConditionExpression, f.IsActive, @Now, @Now, f.ModifiedBy, 0
    FROM dbo.PageField f CROSS JOIN @NewSec n WHERE f.PageSectionId = @HomeActivity AND f.IsDeleted = 0;
    PRINT CONCAT('5b. Field Partner Activity added to Field Partners, fields: ', @@ROWCOUNT);
END

/* 6. Admin Tasks: an Add Task button, and a tap on a task opens its details (both pages exist and Admin may open them). */
UPDATE s SET s.WorkflowJson = JSON_MODIFY(JSON_MODIFY(s.WorkflowJson,
           '$.list.viewAll', JSON_QUERY('{"label":"Add Task","route":"tasks/add","style":"button"}')),
           '$.events.OnRowClick', JSON_QUERY('[{"action":"navigate","route":"tasks/{{Row.id}}"}]')),
       s.ModifiedAt = @Now
FROM dbo.PageSection s JOIN @Page k ON k.Id = s.FeaturePageId
WHERE k.Slug = 'admin/tasks' AND s.IsDeleted = 0 AND JSON_QUERY(s.WorkflowJson, '$.list.viewAll') IS NULL;
PRINT CONCAT('6. Add Task and open-on-tap on Admin Tasks: ', @@ROWCOUNT);

/* 7. Apartment lists (Admin Apartments and My Apartments) are lists of places: a building picture shows when there is no photo. */
UPDATE s SET s.WorkflowJson = CASE WHEN JSON_QUERY(s.WorkflowJson, '$.section') IS NULL
           THEN JSON_MODIFY(s.WorkflowJson, '$.section', JSON_QUERY('{"cssClass":"konnet-places"}'))
           ELSE JSON_MODIFY(s.WorkflowJson, '$.section.cssClass', LTRIM(CONCAT(JSON_VALUE(s.WorkflowJson, '$.section.cssClass'), ' konnet-places'))) END,
       s.ModifiedAt = @Now
FROM dbo.PageSection s JOIN @Page k ON k.Id = s.FeaturePageId
WHERE k.Slug IN ('admin/apartments', 'apartments') AND s.IsDeleted = 0 AND ISJSON(s.WorkflowJson) = 1
  AND ISNULL(JSON_VALUE(s.WorkflowJson, '$.section.cssClass'), '') NOT LIKE '%konnet-places%';
PRINT CONCAT('7. konnet-places on apartment lists: ', @@ROWCOUNT);

/* 8. Admin Tasks: drop-down filters by type and status, and fuller cards: address, date and time, and type on their own
      lines with icons (list.filters and list.lines need the web's list-filters change; without it they are ignored).
      The address, type and start time are added as read-only values, copied from the section's own Location field. */
DECLARE @Tasks int = (SELECT TOP 1 s.Id FROM dbo.PageSection s JOIN @Page k ON k.Id = s.FeaturePageId
                      WHERE k.Slug = 'admin/tasks' AND s.IsDeleted = 0 ORDER BY s.DisplayOrder, s.Id);
DECLARE @TaskLoc int = (SELECT TOP 1 Id FROM dbo.PageField WHERE PageSectionId = @Tasks AND EntityFieldName = 'Location' AND IsDeleted = 0 ORDER BY Id);
IF @Tasks IS NOT NULL AND @TaskLoc IS NOT NULL
BEGIN
    INSERT dbo.PageField (PageSectionId, FieldName, FieldType, Placeholder, EntityFieldName, Tooltip, Value, DisplayOrder, IsRequired, IsVisible, IsReadOnly,
                          Row, Width, CssClass, Style, OptionsJson, ValidationRulesJson, RenderConditionExpression, IsActive, CreatedAt, ModifiedAt, ModifiedBy, IsDeleted)
    SELECT @Tasks, n.FieldName, f.FieldType, NULL, n.EntityFieldName, NULL, NULL, n.DisplayOrder, 0, 1, 1,
           f.Row, f.Width, NULL, NULL, NULL, NULL, NULL, 1, @Now, @Now, f.ModifiedBy, 0
    FROM dbo.PageField f
    CROSS JOIN (VALUES ('Address', 'Address', 6), ('Time', 'StartTime', 7), ('Type', 'TaskType', 8)) n(FieldName, EntityFieldName, DisplayOrder)
    WHERE f.Id = @TaskLoc
      AND NOT EXISTS (SELECT 1 FROM dbo.PageField x WHERE x.PageSectionId = @Tasks AND x.EntityFieldName = n.EntityFieldName AND x.IsDeleted = 0);
    PRINT CONCAT('8a. address, time and type added to Admin Tasks: ', @@ROWCOUNT);
    UPDATE dbo.PageSection
    SET WorkflowJson = JSON_MODIFY(JSON_MODIFY(WorkflowJson,
            '$.list.filters', JSON_QUERY('[{"label":"Type","field":"taskType"},{"label":"Status","field":"status"}]')),
            '$.list.lines', JSON_QUERY('[{"fields":["Address"],"icon":"map-marker-alt"},{"fields":["ScheduledDate","StartTime"],"icon":"calendar-alt"},{"fields":["TaskType"],"icon":"tag"}]')),
        ModifiedAt = @Now
    WHERE Id = @Tasks AND JSON_QUERY(WorkflowJson, '$.list.filters') IS NULL;
    PRINT CONCAT('8b. filters and card lines on Admin Tasks: ', @@ROWCOUNT);
END

COMMIT;

/* Undo (run by hand; restores what this script changed):
BEGIN TRAN;
DECLARE @P int = (SELECT Id FROM dbo.Product WHERE Code = 'KONNET' AND IsDeleted = 0);
-- 1. section titles back to their page titles
UPDATE s SET s.PageTitle = p.PageTitle FROM dbo.PageSection s JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId
WHERE f.ProductId = @P AND s.IsDeleted = 0 AND s.PageTitle IS NULL AND p.Slug IN ('admin/apartments', 'availability/bookings/{id}', 'tasks/{id}');
-- 2. Live location back to the top, default empty message
UPDATE s SET s.DisplayOrder = 0, s.WorkflowJson = JSON_MODIFY(s.WorkflowJson, '$.list.emptyText', NULL)
FROM dbo.PageSection s JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId
WHERE f.ProductId = @P AND p.Slug = 'field-partners' AND s.PageTitle = 'Live location' AND s.IsDeleted = 0;
-- 3. remove the copied photos field
UPDATE pf SET pf.IsDeleted = 1 FROM dbo.PageField pf JOIN dbo.PageSection s ON s.Id = pf.PageSectionId JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId
JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId WHERE f.ProductId = @P AND p.Slug = 'admin/apartments' AND pf.EntityFieldName = 'Photos' AND pf.IsDeleted = 0;
-- 4. no view-all link on Approve Partners
UPDATE s SET s.WorkflowJson = JSON_MODIFY(s.WorkflowJson, '$.list.viewAll', NULL)
FROM dbo.PageSection s JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId
WHERE f.ProductId = @P AND p.Slug = 'admin/dashboard' AND s.PageTitle = 'Approve Partners' AND s.IsDeleted = 0;
-- 5. partner list heading back; remove the activity section copied to Field Partners (and its fields)
UPDATE s SET s.PageTitle = 'Partner list'
FROM dbo.PageSection s JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId
WHERE f.ProductId = @P AND p.Slug = 'field-partners' AND s.PageTitle IS NULL AND s.IsDeleted = 0 AND s.WorkflowJson LIKE '%fieldpartner/list%';
UPDATE pf SET pf.IsDeleted = 1 FROM dbo.PageField pf JOIN dbo.PageSection s ON s.Id = pf.PageSectionId JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId
JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId WHERE f.ProductId = @P AND p.Slug = 'field-partners' AND s.PageTitle = 'Field partner activity' AND pf.IsDeleted = 0;
UPDATE s SET s.IsDeleted = 1
FROM dbo.PageSection s JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId
WHERE f.ProductId = @P AND p.Slug = 'field-partners' AND s.PageTitle = 'Field partner activity' AND s.IsDeleted = 0;
-- 6. no Add Task button or open-on-tap on Admin Tasks
UPDATE s SET s.WorkflowJson = JSON_MODIFY(JSON_MODIFY(s.WorkflowJson, '$.list.viewAll', NULL), '$.events.OnRowClick', NULL)
FROM dbo.PageSection s JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId
WHERE f.ProductId = @P AND p.Slug = 'admin/tasks' AND s.IsDeleted = 0;
-- 7. drop konnet-places
UPDATE s SET s.WorkflowJson = JSON_MODIFY(s.WorkflowJson, '$.section.cssClass', NULLIF(LTRIM(RTRIM(REPLACE(JSON_VALUE(s.WorkflowJson, '$.section.cssClass'), 'konnet-places', ''))), ''))
FROM dbo.PageSection s JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId
WHERE f.ProductId = @P AND p.Slug IN ('admin/apartments', 'apartments') AND s.IsDeleted = 0;
-- 8. no filters or card lines on Admin Tasks; remove the added address, time and type
UPDATE s SET s.WorkflowJson = JSON_MODIFY(JSON_MODIFY(s.WorkflowJson, '$.list.filters', NULL), '$.list.lines', NULL)
FROM dbo.PageSection s JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId
WHERE f.ProductId = @P AND p.Slug = 'admin/tasks' AND s.IsDeleted = 0;
UPDATE pf SET pf.IsDeleted = 1 FROM dbo.PageField pf JOIN dbo.PageSection s ON s.Id = pf.PageSectionId JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId
JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId WHERE f.ProductId = @P AND p.Slug = 'admin/tasks' AND pf.EntityFieldName IN ('Address', 'StartTime', 'TaskType') AND pf.IsDeleted = 0;
COMMIT;
*/

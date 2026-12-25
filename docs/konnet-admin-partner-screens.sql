/* Konnet draft metadata (PlatformDB): the Admin's partner screens, as on the Admin slide.
   Data only, nothing published. Idempotent, one transaction, undo block at the end (run by hand).
   No feature changes what it does or who can use it: every page here is in the Field Partners feature, which only
   Admin may open, and the data comes from Admin-only reads.

   Run it only after both of these are on the server the app talks to:
   - dowhatta.api PR 61 (api/product/konnet/partners, api/product/konnet/partners/{id}, and fieldPartnerTrend and
     partnerActivity on api/product/konnet/home/admin). The read guard allows these GETs once the published metadata
     names them in a callApi, which this script does.
   - the dowhatta.web list-filters change (trend arrows on tiles, progress bars and detail lines on cards). Without it
     the trend and the lines are ignored and the pages still work.

   1. Home: the Field Partners tile shows this week's trend beside its number (an arrow and the change).
   2. Home: "Partner progress", one card per partner with tasks today: photo, name, city, the task they are on, and a
      progress bar of today's tasks done. A tap opens the partner.
   3. Field Partners: the partner list reads the partner cards (api/product/konnet/partners), so each card has the
      partner's photo, today's summary ("3 of 5 tasks done · On: Survey") and a progress bar. Phone and vehicle are no
      longer on the card (they move to the partner's page). A tap opens the partner.
   4. A new page, Field Partner (field-partners/{id}): the partner's profile, today's progress, today's tasks and all
      their tasks. A tap on a task opens it.
   5. The footer shows icons only (app.footerLabels in the product settings; needs API PR 63 and the web footer change). */
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET XACT_ABORT ON;
SET NOCOUNT ON;
DECLARE @Now datetimeoffset = SYSDATETIMEOFFSET();
DECLARE @ProductId int = (SELECT Id FROM dbo.Product WHERE Code = 'KONNET' AND IsDeleted = 0);
IF @ProductId IS NULL THROW 50001, 'No live product with code KONNET', 1;

DECLARE @Page TABLE (Slug nvarchar(200), Id int, FeatureId int);
INSERT @Page SELECT p.Slug, p.Id, p.ProductFeatureId FROM dbo.FeaturePage p JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId
WHERE f.ProductId = @ProductId AND p.IsDeleted = 0 AND f.IsDeleted = 0;

DECLARE @Dashboard int = (SELECT Id FROM @Page WHERE Slug = 'admin/dashboard');
DECLARE @Partners int = (SELECT Id FROM @Page WHERE Slug = 'field-partners');
DECLARE @PartnersFeature int = (SELECT FeatureId FROM @Page WHERE Slug = 'field-partners');
IF @Dashboard IS NULL OR @Partners IS NULL THROW 50002, 'Konnet admin/dashboard or field-partners page not found', 1;

-- Plain fields are copied from the partner list's Name field (its row, width and the rest), with their own name and type.
DECLARE @PartnerList int = (SELECT TOP 1 s.Id FROM dbo.PageSection s WHERE s.FeaturePageId = @Partners AND s.IsDeleted = 0
                            AND s.WorkflowJson LIKE '%/api/product/fieldpartner/list%' ORDER BY s.DisplayOrder, s.Id);
DECLARE @NameField int = (SELECT TOP 1 Id FROM dbo.PageField WHERE PageSectionId = @PartnerList AND EntityFieldName = 'FullName' AND IsDeleted = 0 ORDER BY Id);
-- Fields to add, by section key; FieldType 1 text, 2 label, 7 date, 13 phone, 34 photo, 47 progress bar.
DECLARE @Field TABLE (Sec nvarchar(20), FieldName nvarchar(100), FieldType int, EntityFieldName nvarchar(100), DisplayOrder int);

BEGIN TRAN;

/* 1. The Field Partners tile's trend (its optionsJson; the tile has none today). */
UPDATE f SET f.OptionsJson = '{"trend":"fieldPartnerTrend.direction","trendText":"fieldPartnerTrend.change"}', f.ModifiedAt = @Now
FROM dbo.PageField f JOIN dbo.PageSection s ON s.Id = f.PageSectionId
WHERE s.FeaturePageId = @Dashboard AND s.IsDeleted = 0 AND f.IsDeleted = 0 AND f.EntityFieldName = 'FieldPartnersTile' AND f.OptionsJson IS NULL;
PRINT CONCAT('1. trend on the Field Partners tile: ', @@ROWCOUNT);

/* 2. Home: Partner progress, after Field partner activity. */
DECLARE @Progress int = (SELECT TOP 1 Id FROM dbo.PageSection WHERE FeaturePageId = @Dashboard AND PageTitle = 'Partner progress' AND IsDeleted = 0);
IF @Progress IS NULL
BEGIN
    DECLARE @After int = ISNULL((SELECT MAX(DisplayOrder) FROM dbo.PageSection WHERE FeaturePageId = @Dashboard AND IsDeleted = 0 AND PageTitle = 'Field partner activity'), 1);
    INSERT dbo.PageSection (FeaturePageId, PageTitle, EntityName, Description, DisplayOrder, IsVisible, LayoutTemplate, SaveConfigJson, WorkflowJson, IsPublic, IsActive, CreatedAt, ModifiedAt, ModifiedBy, IsDeleted)
    VALUES (@Dashboard, 'Partner progress', 'FieldPartner', NULL, @After, 1, 8, NULL,
            '{"events":{"OnLoad":[{"action":"callApi","url":"/api/product/konnet/home/admin","httpMethod":"GET","resultPath":"partnerActivity","bindAs":"list"}],"OnRowClick":[{"action":"navigate","route":"field-partners/{{Row.partnerId}}"}]},"list":{"refresh":false,"search":false,"emptyText":"No partner has tasks today","lines":[{"fields":["CurrentTask.Title"],"icon":"clipboard-list"}],"viewAll":{"label":"View all","route":"field-partners"}},"section":{"cssClass":"konnet-admin konnet-panel"}}',
            0, 1, @Now, @Now, NULL, 0);
    SET @Progress = SCOPE_IDENTITY();
    INSERT @Field VALUES ('progress', 'Photo', 34, 'PhotoFileId', 0), ('progress', 'Name', 1, 'FullName', 1), ('progress', 'City', 1, 'City', 2),
                         ('progress', 'On task', 1, 'CurrentTask.Title', 3), ('progress', 'Done today', 47, 'Percent', 4);
    PRINT '2. Partner progress added to Home';
END
-- A Partner progress section made by an earlier run gets no search box either (one card per partner fits without one).
UPDATE dbo.PageSection SET WorkflowJson = JSON_MODIFY(WorkflowJson, '$.list.search', CAST(0 AS bit)), ModifiedAt = @Now
WHERE FeaturePageId = @Dashboard AND PageTitle = 'Partner progress' AND IsDeleted = 0 AND JSON_VALUE(WorkflowJson, '$.list.search') IS NULL;

/* 3. Field Partners: the list reads the partner cards. */
UPDATE dbo.PageSection
SET WorkflowJson = JSON_MODIFY(REPLACE(WorkflowJson, '"/api/product/fieldpartner/list"', '"/api/product/konnet/partners"'),
                   '$.events.OnRowClick', JSON_QUERY('[{"action":"navigate","route":"field-partners/{{Row.id}}"}]')),
    ModifiedAt = @Now
WHERE Id = @PartnerList AND JSON_QUERY(WorkflowJson, '$.events.OnRowClick') IS NULL;
PRINT CONCAT('3a. partner list reads the partner cards and opens a partner: ', @@ROWCOUNT);
UPDATE dbo.PageField SET EntityFieldName = 'PhotoFileId', ModifiedAt = @Now
WHERE PageSectionId = @PartnerList AND IsDeleted = 0 AND EntityFieldName = 'ProfilePhoto';
UPDATE dbo.PageField SET IsVisible = 0, ModifiedAt = @Now
WHERE PageSectionId = @PartnerList AND IsDeleted = 0 AND IsVisible = 1 AND EntityFieldName IN ('MobileNumber', 'VehicleType');
PRINT CONCAT('3b. phone and vehicle off the partner card: ', @@ROWCOUNT);
IF NOT EXISTS (SELECT 1 FROM dbo.PageField WHERE PageSectionId = @PartnerList AND EntityFieldName = 'Summary' AND IsDeleted = 0)
    INSERT @Field VALUES ('list', 'Today', 1, 'Summary', 6), ('list', 'Done today', 47, 'Percent', 7);

/* 4. The Field Partner page, in the Field Partners feature (so Admin only, as that feature is). */
DECLARE @Detail int = (SELECT Id FROM @Page WHERE Slug = 'field-partners/{id}');
IF @Detail IS NULL
BEGIN
    INSERT dbo.FeaturePage (ProductFeatureId, Slug, PageTitle, Description, EntityName, DisplayOrder, IsVisible, LayoutTemplate, IsPublic,
                            SaveConfigJson, WorkflowJson, ShowInMenu, Version, AccessRoles, MetaTitle, MetaDescription, MetaKeywords,
                            WorkflowStage, WorkflowStatus, RequiresApproval, IsEditableInStage, ParentPageId, IsActive, CreatedAt, ModifiedAt, ModifiedBy, IsDeleted)
    VALUES (@PartnersFeature, 'field-partners/{id}', 'Field Partner', 'One field partner, opened from Field Partners or Home', 'FieldPartner', 90, 1, NULL, 0,
            NULL, NULL, 0, NULL, NULL, NULL, NULL, NULL, NULL, NULL, 0, 0, NULL, 1, @Now, @Now, NULL, 0);
    SET @Detail = SCOPE_IDENTITY();
    DECLARE @One nvarchar(200) = '/api/product/konnet/partners/{{Route.id}}';
    DECLARE @S TABLE (Sec nvarchar(20), Title nvarchar(100), DisplayOrder int, LayoutTemplate int, WorkflowJson nvarchar(max), Id int NULL);
    INSERT @S (Sec, Title, DisplayOrder, LayoutTemplate, WorkflowJson) VALUES
      ('profile', '', 0, 8, CONCAT('{"events":{"OnLoad":[{"action":"callApi","url":"', @One, '","httpMethod":"GET","resultPath":"profile","bindAs":"object"}]}}')),
      ('today', 'Today', 1, NULL, CONCAT('{"events":{"OnLoad":[{"action":"callApi","url":"', @One, '","httpMethod":"GET","resultPath":"todayProgress","bindAs":"object"}]},"section":{"cssClass":"konnet-admin konnet-activity"}}')),
      ('todaytasks', 'Today''s tasks', 2, 8, CONCAT('{"events":{"OnLoad":[{"action":"callApi","url":"', @One, '","httpMethod":"GET","resultPath":"todayTasks","bindAs":"list"}],"OnRowClick":[{"action":"navigate","route":"tasks/{{Row.id}}"}]},"list":{"refresh":false,"emptyText":"No tasks today","lines":[{"fields":["Address"],"icon":"map-marker-alt"},{"fields":["StartTime"],"icon":"clock"}]},"section":{"cssClass":"konnet-admin konnet-panel"}}')),
      ('alltasks', 'All tasks', 3, 8, CONCAT('{"events":{"OnLoad":[{"action":"callApi","url":"', @One, '","httpMethod":"GET","resultPath":"tasks","bindAs":"list"}],"OnRowClick":[{"action":"navigate","route":"tasks/{{Row.id}}"}]},"list":{"emptyText":"No tasks yet","filters":[{"label":"Status","field":"status"}],"lines":[{"fields":["ScheduledDate","StartTime"],"icon":"calendar-alt"}]},"section":{"cssClass":"konnet-admin konnet-panel"}}'));
    DECLARE @Ids TABLE (Id int, Title nvarchar(100), DisplayOrder int);
    INSERT dbo.PageSection (FeaturePageId, PageTitle, EntityName, Description, DisplayOrder, IsVisible, LayoutTemplate, SaveConfigJson, WorkflowJson, IsPublic, IsActive, CreatedAt, ModifiedAt, ModifiedBy, IsDeleted)
    OUTPUT INSERTED.Id, INSERTED.PageTitle, INSERTED.DisplayOrder INTO @Ids
    SELECT @Detail, Title, CASE Sec WHEN 'alltasks' THEN 'PartnerTask' WHEN 'todaytasks' THEN 'PartnerTask' ELSE 'FieldPartner' END, NULL, DisplayOrder, 1, LayoutTemplate, NULL, WorkflowJson, 0, 1, @Now, @Now, NULL, 0
    FROM @S;
    UPDATE s SET s.Id = i.Id FROM @S s JOIN @Ids i ON i.DisplayOrder = s.DisplayOrder;
    INSERT @Field VALUES
      ('profile', 'Photo', 34, 'PhotoFileId', 0), ('profile', 'Name', 1, 'FullName', 1), ('profile', 'City', 1, 'City', 2),
      ('profile', 'Vehicle', 1, 'VehicleType', 3), ('profile', 'Mobile', 13, 'MobileNumber', 4), ('profile', 'Status', 1, 'ApprovalStatus', 5),
      ('today', 'Done today', 2, 'Completed', 1), ('today', 'Tasks today', 2, 'Total', 2), ('today', 'Progress', 47, 'Percent', 3),
      ('todaytasks', 'Location', 1, 'Location', 1), ('todaytasks', 'Task', 1, 'Title', 2), ('todaytasks', 'Address', 1, 'Address', 3),
      ('todaytasks', 'Time', 1, 'StartTime', 4), ('todaytasks', 'Status', 1, 'Status', 5),
      ('alltasks', 'Location', 1, 'Location', 1), ('alltasks', 'Task', 1, 'Title', 2), ('alltasks', 'Date', 7, 'ScheduledDate', 3),
      ('alltasks', 'Time', 1, 'StartTime', 4), ('alltasks', 'Status', 1, 'Status', 5);
    PRINT '4. Field Partner page added';
END

-- The fields of 2, 3 and 4, copied from the Name field with their own name, type and order.
INSERT dbo.PageField (PageSectionId, FieldName, FieldType, Placeholder, EntityFieldName, Tooltip, Value, DisplayOrder, IsRequired, IsVisible, IsReadOnly,
                      Row, Width, CssClass, Style, OptionsJson, ValidationRulesJson, RenderConditionExpression, IsActive, CreatedAt, ModifiedAt, ModifiedBy, IsDeleted)
SELECT CASE n.Sec WHEN 'progress' THEN @Progress WHEN 'list' THEN @PartnerList ELSE (SELECT Id FROM @S WHERE Sec = n.Sec) END,
       n.FieldName, n.FieldType, NULL, n.EntityFieldName, NULL, NULL, n.DisplayOrder, 0, 1, 1,
       t.Row, t.Width, NULL, NULL, NULL, NULL, NULL, 1, @Now, @Now, t.ModifiedBy, 0
FROM @Field n CROSS JOIN dbo.PageField t WHERE t.Id = @NameField;
PRINT CONCAT('fields added: ', @@ROWCOUNT);

/* 5. Konnet's footer shows icons only (Product.WorkflowJson app.footerLabels, sent to the app as appSettings by API PR 63,
      so Studio can switch the words back on). The other keys in the JSON are left as they are. */
UPDATE dbo.Product
SET WorkflowJson = CASE WHEN ISJSON(WorkflowJson) = 1 AND JSON_QUERY(WorkflowJson, '$.app') IS NOT NULL
                        THEN JSON_MODIFY(WorkflowJson, '$.app.footerLabels', CAST(0 AS bit))
                        ELSE JSON_MODIFY(CASE WHEN ISJSON(WorkflowJson) = 1 THEN WorkflowJson ELSE '{}' END, '$.app', JSON_QUERY('{"footerLabels":false}')) END,
    ModifiedAt = @Now
WHERE Id = @ProductId AND ISNULL(JSON_VALUE(WorkflowJson, '$.app.footerLabels'), '') <> 'false';
PRINT CONCAT('5. footer icons only: ', @@ROWCOUNT);

COMMIT;

/* Undo (run by hand; restores what this script changed):
BEGIN TRAN;
DECLARE @P int = (SELECT Id FROM dbo.Product WHERE Code = 'KONNET' AND IsDeleted = 0);
DECLARE @Pg TABLE (Slug nvarchar(200), Id int);
INSERT @Pg SELECT p.Slug, p.Id FROM dbo.FeaturePage p JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId WHERE f.ProductId = @P AND p.IsDeleted = 0;
-- 4. remove the Field Partner page, its sections and fields
UPDATE pf SET pf.IsDeleted = 1 FROM dbo.PageField pf JOIN dbo.PageSection s ON s.Id = pf.PageSectionId JOIN @Pg g ON g.Id = s.FeaturePageId WHERE g.Slug = 'field-partners/{id}';
UPDATE s SET s.IsDeleted = 1 FROM dbo.PageSection s JOIN @Pg g ON g.Id = s.FeaturePageId WHERE g.Slug = 'field-partners/{id}';
UPDATE p SET p.IsDeleted = 1 FROM dbo.FeaturePage p JOIN @Pg g ON g.Id = p.Id WHERE g.Slug = 'field-partners/{id}';
-- 3. the partner list back to fieldpartner/list, no tap, the photo field's old name, phone and vehicle back, no summary or bar
UPDATE s SET s.WorkflowJson = JSON_MODIFY(REPLACE(s.WorkflowJson, '"/api/product/konnet/partners"', '"/api/product/fieldpartner/list"'), '$.events.OnRowClick', NULL)
FROM dbo.PageSection s JOIN @Pg g ON g.Id = s.FeaturePageId WHERE g.Slug = 'field-partners' AND s.IsDeleted = 0 AND s.WorkflowJson LIKE '%"/api/product/konnet/partners"%';
UPDATE pf SET pf.EntityFieldName = CASE pf.EntityFieldName WHEN 'PhotoFileId' THEN 'ProfilePhoto' ELSE pf.EntityFieldName END,
              pf.IsVisible = CASE WHEN pf.EntityFieldName IN ('MobileNumber', 'VehicleType') THEN 1 ELSE pf.IsVisible END,
              pf.IsDeleted = CASE WHEN pf.EntityFieldName IN ('Summary', 'Percent') THEN 1 ELSE pf.IsDeleted END
FROM dbo.PageField pf JOIN dbo.PageSection s ON s.Id = pf.PageSectionId JOIN @Pg g ON g.Id = s.FeaturePageId
WHERE g.Slug = 'field-partners' AND s.IsDeleted = 0 AND pf.IsDeleted = 0 AND s.WorkflowJson LIKE '%fieldpartner/list%';
-- 2. remove Partner progress from Home
UPDATE pf SET pf.IsDeleted = 1 FROM dbo.PageField pf JOIN dbo.PageSection s ON s.Id = pf.PageSectionId JOIN @Pg g ON g.Id = s.FeaturePageId
WHERE g.Slug = 'admin/dashboard' AND s.PageTitle = 'Partner progress';
UPDATE s SET s.IsDeleted = 1 FROM dbo.PageSection s JOIN @Pg g ON g.Id = s.FeaturePageId WHERE g.Slug = 'admin/dashboard' AND s.PageTitle = 'Partner progress';
-- 1. no trend on the Field Partners tile
UPDATE pf SET pf.OptionsJson = NULL FROM dbo.PageField pf JOIN dbo.PageSection s ON s.Id = pf.PageSectionId JOIN @Pg g ON g.Id = s.FeaturePageId
WHERE g.Slug = 'admin/dashboard' AND pf.EntityFieldName = 'FieldPartnersTile' AND pf.OptionsJson LIKE '%fieldPartnerTrend%';
-- 5. footer words back to the product default
UPDATE dbo.Product SET WorkflowJson = JSON_MODIFY(WorkflowJson, '$.app.footerLabels', NULL) WHERE Id = @P AND ISJSON(WorkflowJson) = 1;
COMMIT;
*/

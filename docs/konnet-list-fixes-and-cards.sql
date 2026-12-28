/* Konnet draft metadata (PlatformDB): fixes the deck review found, and the deck's task cards. Data only, nothing
   published, idempotent, one transaction. Found by page slug and section title.

   1. Field Partners (field-partners, "Partner list") had no data source: it now loads GET /api/product/fieldpartner/GetAll
      and shows each partner as a card (layoutTemplate 8).
   2. Promotion Requests (promote/requests, "Requests") had no data source: it now loads GET /api/product/promotionpost/GetAll
      as cards, the status as a badge.
   3. Brand Dashboard (brand/dashboard, "My bookings") showed the apartment's id: it now shows the apartment, brand and event
      names that GET /api/product/booking/mine already returns, as cards with a status badge.
   4. My Tasks (tasks, "Tasks") as the deck's task cards: the place as the title, then the task and date, the status as a
      badge. Its Start and Mark done buttons stay. */
SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;

DECLARE @ProductId int = (SELECT Id FROM dbo.Product WHERE Code = 'KONNET' AND IsDeleted = 0);
IF @ProductId IS NULL THROW 50001, 'No live product with code KONNET', 1;
DECLARE @Now datetimeoffset = SYSDATETIMEOFFSET();

DECLARE @s TABLE (Slug nvarchar(256), Title nvarchar(256), Id int);
INSERT @s (Slug, Title, Id)
SELECT v.Slug, v.Title, (SELECT TOP 1 s.Id FROM dbo.PageSection s JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId
                         JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId
                         WHERE f.ProductId = @ProductId AND p.Slug = v.Slug AND s.PageTitle = v.Title AND s.IsDeleted = 0 AND p.IsDeleted = 0 ORDER BY s.Id)
FROM (VALUES ('field-partners','Partner list'), ('promote/requests','Requests'), ('brand/dashboard','My bookings'), ('tasks','Tasks')) v(Slug, Title);
IF EXISTS (SELECT 1 FROM @s WHERE Id IS NULL) THROW 50002, 'A section to fix is missing', 1;
DECLARE @Partners int = (SELECT Id FROM @s WHERE Slug = 'field-partners'),
        @Requests int = (SELECT Id FROM @s WHERE Slug = 'promote/requests'),
        @Bookings int = (SELECT Id FROM @s WHERE Slug = 'brand/dashboard'),
        @Tasks    int = (SELECT Id FROM @s WHERE Slug = 'tasks');

BEGIN TRAN;

/* 1. Field Partners */
UPDATE dbo.PageSection SET LayoutTemplate = 8, ModifiedAt = @Now,
       WorkflowJson = N'{"events":{"OnLoad":[{"action":"callApi","url":"/api/product/fieldpartner/GetAll","httpMethod":"GET","bindAs":"list"}]},"list":{"search":true}}'
WHERE Id = @Partners AND (WorkflowJson IS NULL OR WorkflowJson NOT LIKE N'%fieldpartner/GetAll%' OR ISNULL(LayoutTemplate, 0) <> 8);

/* 2. Promotion Requests */
UPDATE dbo.PageSection SET LayoutTemplate = 8, ModifiedAt = @Now,
       WorkflowJson = N'{"events":{"OnLoad":[{"action":"callApi","url":"/api/product/promotionpost/GetAll","httpMethod":"GET","bindAs":"list"}]},"list":{"search":true}}'
WHERE Id = @Requests AND (WorkflowJson IS NULL OR WorkflowJson NOT LIKE N'%promotionpost/GetAll%' OR ISNULL(LayoutTemplate, 0) <> 8);
UPDATE dbo.PageField SET OptionsJson = N'[{"Text":"Open","Value":"Open","Style":"info"},{"Text":"Closed","Value":"Closed","Style":"neutral"}]', ModifiedAt = @Now
WHERE PageSectionId = @Requests AND EntityFieldName = 'Status' AND IsDeleted = 0 AND ISNULL(OptionsJson, N'') NOT LIKE N'%"Style"%';

/* 3. Brand Dashboard bookings: names, not ids */
UPDATE dbo.PageSection SET LayoutTemplate = 8, ModifiedAt = @Now WHERE Id = @Bookings AND ISNULL(LayoutTemplate, 0) <> 8;
UPDATE dbo.PageField SET EntityFieldName = 'ApartmentName', DisplayOrder = 1, ModifiedAt = @Now
WHERE PageSectionId = @Bookings AND EntityFieldName = 'ApartmentId' AND IsDeleted = 0;
UPDATE fd SET fd.DisplayOrder = o.N, fd.ModifiedAt = @Now
FROM dbo.PageField fd JOIN (VALUES ('ApartmentName',1), ('BookingDate',2), ('EventName',3), ('Amount',4), ('Status',5)) o(E, N) ON o.E = fd.EntityFieldName
WHERE fd.PageSectionId = @Bookings AND fd.IsDeleted = 0 AND fd.DisplayOrder <> o.N;
DECLARE @b TABLE (EntityFieldName nvarchar(256), FieldName nvarchar(256), DisplayOrder int);
INSERT @b VALUES ('EventName','Event',3);
INSERT dbo.PageField (PageSectionId, FieldName, FieldType, EntityFieldName, DisplayOrder, IsRequired, IsVisible, IsReadOnly, Row, Width, IsActive, IsDeleted, CreatedAt)
SELECT @Bookings, b.FieldName, 2, b.EntityFieldName, b.DisplayOrder, 0, 1, 1, 1, 6, 1, 0, @Now FROM @b b
WHERE NOT EXISTS (SELECT 1 FROM dbo.PageField x WHERE x.PageSectionId = @Bookings AND x.EntityFieldName = b.EntityFieldName AND x.IsDeleted = 0);
UPDATE dbo.PageField SET OptionsJson = N'[{"Text":"Confirmed","Value":"Confirmed","Style":"success"},{"Text":"Pending","Value":"Pending","Style":"warning"},{"Text":"Cancelled","Value":"Cancelled","Style":"danger"}]', ModifiedAt = @Now
WHERE PageSectionId = @Bookings AND EntityFieldName = 'Status' AND IsDeleted = 0 AND ISNULL(OptionsJson, N'') NOT LIKE N'%"Style"%';

/* 4. My Tasks as task cards */
UPDATE dbo.PageSection SET LayoutTemplate = 8, ModifiedAt = @Now WHERE Id = @Tasks AND ISNULL(LayoutTemplate, 0) <> 8;
UPDATE fd SET fd.DisplayOrder = o.N, fd.ModifiedAt = @Now
FROM dbo.PageField fd JOIN (VALUES ('Location',1), ('Title',2), ('ScheduledDate',3), ('Status',4)) o(E, N) ON o.E = fd.EntityFieldName
WHERE fd.PageSectionId = @Tasks AND fd.IsDeleted = 0 AND fd.DisplayOrder <> o.N;
UPDATE dbo.PageField SET OptionsJson = N'[{"Text":"Completed","Value":"Completed","Style":"success"},{"Text":"Check-in","Value":"Check-in","Style":"success"},{"Text":"In Progress","Value":"In Progress","Style":"info"},{"Text":"Pending","Value":"Pending","Style":"warning"}]', ModifiedAt = @Now
WHERE PageSectionId = @Tasks AND EntityFieldName = 'Status' AND IsDeleted = 0 AND ISNULL(OptionsJson, N'') NOT LIKE N'%"Style"%';

COMMIT;

SELECT s.Slug, ps.LayoutTemplate, LEFT(ps.WorkflowJson, 90) AS Workflow FROM @s s JOIN dbo.PageSection ps ON ps.Id = s.Id;

/* Undo (run by hand). It assumes these sections had no layout template, no WorkflowJson (the first two) and no status
   styles before this script, which is what the script's own checks look for; adjust if a section was set up otherwise.
BEGIN TRAN;
DECLARE @Ids TABLE (Id int);
INSERT @Ids SELECT s.Id FROM dbo.PageSection s JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId JOIN dbo.Product pr ON pr.Id = f.ProductId
  WHERE pr.Code = 'KONNET' AND s.IsDeleted = 0 AND p.IsDeleted = 0
    AND ((p.Slug = 'field-partners' AND s.PageTitle = 'Partner list') OR (p.Slug = 'promote/requests' AND s.PageTitle = 'Requests')
      OR (p.Slug = 'brand/dashboard' AND s.PageTitle = 'My bookings') OR (p.Slug = 'tasks' AND s.PageTitle = 'Tasks'));
UPDATE dbo.PageSection SET LayoutTemplate = NULL WHERE Id IN (SELECT Id FROM @Ids);
UPDATE s SET WorkflowJson = NULL FROM dbo.PageSection s JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId
  WHERE s.Id IN (SELECT Id FROM @Ids) AND p.Slug IN ('field-partners', 'promote/requests');
UPDATE dbo.PageField SET OptionsJson = NULL WHERE PageSectionId IN (SELECT Id FROM @Ids) AND EntityFieldName = 'Status' AND OptionsJson LIKE N'%"Style"%';
UPDATE f SET EntityFieldName = 'ApartmentId' FROM dbo.PageField f JOIN dbo.PageSection s ON s.Id = f.PageSectionId JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId
  WHERE p.Slug = 'brand/dashboard' AND s.Id IN (SELECT Id FROM @Ids) AND f.EntityFieldName = 'ApartmentName' AND f.IsDeleted = 0;
UPDATE f SET IsDeleted = 1 FROM dbo.PageField f JOIN dbo.PageSection s ON s.Id = f.PageSectionId JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId
  WHERE p.Slug = 'brand/dashboard' AND s.Id IN (SELECT Id FROM @Ids) AND f.EntityFieldName = 'EventName';
COMMIT;
   Field order (DisplayOrder) is not restored. */

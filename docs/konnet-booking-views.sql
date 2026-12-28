/* Konnet draft metadata (PlatformDB): the booking views of the deck (slide 6, Apartment Partner, and the Admin bookings).
   NOT APPLIED to any database: run it by hand after Arul says yes. Data only, no schema change, nothing published.
   Idempotent (natural keys: page slug, section title, entity field name), one transaction, undo block at the end.
   Needs the API of this PR (GET /api/product/konnet/bookings/...) and the web's layoutTemplate 10 (Heatmap); an older web
   draws the heatmap section as a plain card with the day rows. Run after konnet-partner-cards.sql (its Bookings list and
   admin/approvals page are used here).

   1. Page "availability/forecast" ("Forecast", Apartment Partner and Admin), feature of availability/bookings:
        - "Heatmap calendar": one calendar per month for this and next month, each day shaded by its live bookings (layoutTemplate 10).
        - "Booking forecast (estimate)": expected bookings for the next four weeks, an average of the last eight; says why when
          there is too little history, and shows no numbers then. Also the bookings already made for those weeks.
        - "Event popularity": events by number of bookings at the partner's apartments.
      An Apartment Partner sees only the apartments with their number as contact; Admin sees all (the API decides, not this page).
   2. Page "availability/bookings/{id}" ("Event details"): one booking with names, and the forecast for its apartment.
      A tap on a row of the Apartment Partner's Bookings list opens it.
   3. Page "admin/bookings" ("All bookings", Admin): every booking with brand, apartment, partner and event names, with tabs by status.
   4. Menus: Forecast for the Apartment Partner (next to Bookings), All bookings for Admin (next to Approvals). Same platforms as those items.
   Field types (PageFieldType): 2 Label, 7 Date, 41 Currency. Section layoutTemplate: 8 Cards, 10 Heatmap. */
SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;

DECLARE @ProductId int = (SELECT Id FROM dbo.Product WHERE Code = 'KONNET' AND IsDeleted = 0);
IF @ProductId IS NULL THROW 50001, 'No live product with code KONNET', 1;
DECLARE @Now datetimeoffset = SYSDATETIMEOFFSET();
DECLARE @BookingStatus nvarchar(max) = N'[{"Text":"Confirmed","Value":"Confirmed","Style":"success"},{"Text":"Pending","Value":"Pending","Style":"warning"},{"Text":"Cancelled","Value":"Cancelled","Style":"danger"}]';

DECLARE @BookingsFeature int = (SELECT TOP 1 p.ProductFeatureId FROM dbo.FeaturePage p JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId
                                WHERE f.ProductId = @ProductId AND f.IsDeleted = 0 AND p.IsDeleted = 0 AND p.Slug = 'availability/bookings');
IF @BookingsFeature IS NULL THROW 50002, 'Page availability/bookings not found', 1;
DECLARE @BookingsPage int = (SELECT TOP 1 Id FROM dbo.FeaturePage WHERE ProductFeatureId = @BookingsFeature AND Slug = 'availability/bookings' AND IsDeleted = 0);
DECLARE @AdminFeature int = (SELECT TOP 1 p.ProductFeatureId FROM dbo.FeaturePage p JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId
                             WHERE f.ProductId = @ProductId AND f.IsDeleted = 0 AND p.IsDeleted = 0 AND p.Slug = 'admin/approvals');
IF @AdminFeature IS NULL THROW 50003, 'Page admin/approvals not found', 1;
DECLARE @AdminRole int = (SELECT Id FROM dbo.ProductRole WHERE ProductId = @ProductId AND RoleKey = 'Admin' AND IsDeleted = 0);
DECLARE @ApartmentRole int = (SELECT Id FROM dbo.ProductRole WHERE ProductId = @ProductId AND RoleKey = 'ApartmentPartner' AND IsDeleted = 0);
IF @AdminRole IS NULL OR @ApartmentRole IS NULL THROW 50004, 'Role Admin or ApartmentPartner not found', 1;

BEGIN TRAN;

/* ---------- Pages ---------- */
DECLARE @pages TABLE (FeatureId int, Slug nvarchar(256), Title nvarchar(256), Description nvarchar(1000), EntityName nvarchar(256), DisplayOrder int, Id int NULL);
INSERT @pages (FeatureId, Slug, Title, Description, EntityName, DisplayOrder) VALUES
 (@BookingsFeature, 'availability/forecast',      'Forecast',      'Booking heatmap, forecast (an estimate) and event popularity', 'Booking', 80),
 (@BookingsFeature, 'availability/bookings/{id}', 'Event details', 'One booking, opened from Bookings, with the forecast for its apartment', 'Booking', 90),
 (@AdminFeature,    'admin/bookings',             'All bookings',  'Every booking with brand, apartment, partner and event names', 'Booking', 40);
INSERT dbo.FeaturePage (ProductFeatureId, Slug, PageTitle, Description, EntityName, DisplayOrder, IsVisible, IsPublic, ShowInMenu,
                        RequiresApproval, IsEditableInStage, IsActive, IsDeleted, CreatedAt)
SELECT n.FeatureId, n.Slug, n.Title, n.Description, n.EntityName, n.DisplayOrder, 1, 0, 0, 0, 0, 1, 0, @Now
FROM @pages n
WHERE NOT EXISTS (SELECT 1 FROM dbo.FeaturePage x WHERE x.ProductFeatureId = n.FeatureId AND x.Slug = n.Slug AND x.IsDeleted = 0);
UPDATE n SET n.Id = p.Id FROM @pages n JOIN dbo.FeaturePage p ON p.ProductFeatureId = n.FeatureId AND p.Slug = n.Slug AND p.IsDeleted = 0;

/* ---------- Sections: OnLoad calls the booking views API ---------- */
DECLARE @Api nvarchar(200) = N'/api/product/konnet/bookings';
DECLARE @sections TABLE (Slug nvarchar(256), Title nvarchar(256), Description nvarchar(1000), Template int, DisplayOrder int, Workflow nvarchar(max), Id int NULL);
INSERT @sections (Slug, Title, Description, Template, DisplayOrder, Workflow) VALUES
 ('availability/forecast', 'Heatmap calendar', 'Bookings per day (cancelled ones left out). Darker means more.', 10, 1,
  N'{"events":{"OnLoad":[{"action":"callApi","url":"' + @Api + N'/heatmap?date={{Today}}&months=2","httpMethod":"GET","bindAs":"list"}]},"list":{"refresh":false,"search":false}}'),
 ('availability/forecast', 'Booking forecast (estimate)', 'An estimate from the average of your last 8 weeks of bookings, not a promise.', NULL, 2,
  N'{"events":{"OnLoad":[{"action":"callApi","url":"' + @Api + N'/forecast?date={{Today}}","httpMethod":"GET","bindAs":"object"}]}}'),
 ('availability/forecast', 'Event popularity', 'Events by number of bookings at your apartments.', 8, 3,
  N'{"events":{"OnLoad":[{"action":"callApi","url":"' + @Api + N'/popularity","httpMethod":"GET","bindAs":"list"}]},"list":{"refresh":false,"search":false,"emptyText":"No bookings yet, so no event has a ranking"}}'),
 ('availability/bookings/{id}', 'Event details', NULL, NULL, 1,
  N'{"events":{"OnLoad":[{"action":"callApi","url":"' + @Api + N'/{{Route.id}}?date={{Today}}","httpMethod":"GET","bindAs":"object"}]}}'),
 ('availability/bookings/{id}', 'Forecast (estimate)', 'An estimate for this apartment from the average of its last 8 weeks of bookings, not a promise.', NULL, 2,
  N'{"events":{"OnLoad":[{"action":"callApi","url":"' + @Api + N'/{{Route.id}}?date={{Today}}","httpMethod":"GET","resultPath":"forecast","bindAs":"object"}]}}'),
 ('admin/bookings', 'Bookings', NULL, 8, 1,
  N'{"events":{"OnLoad":[{"action":"callApi","url":"' + @Api + N'/admin","httpMethod":"GET","bindAs":"list"}]},"list":{"search":true,"refresh":false,"emptyText":"No bookings yet",'
  + N'"tabs":[{"label":"All"},{"label":"Pending","field":"status","values":["Pending"]},{"label":"Confirmed","field":"status","values":["Confirmed"]},{"label":"Cancelled","field":"status","values":["Cancelled"]}]}}');
INSERT dbo.PageSection (FeaturePageId, PageTitle, Description, EntityName, DisplayOrder, LayoutTemplate, IsVisible, IsPublic, IsActive, IsDeleted, CreatedAt, WorkflowJson)
SELECT p.Id, s.Title, s.Description, 'Booking', s.DisplayOrder, s.Template, 1, 0, 1, 0, @Now, s.Workflow
FROM @sections s JOIN @pages p ON p.Slug = s.Slug
WHERE NOT EXISTS (SELECT 1 FROM dbo.PageSection x WHERE x.FeaturePageId = p.Id AND x.PageTitle = s.Title AND x.IsDeleted = 0);
UPDATE s SET s.Id = x.Id FROM @sections s JOIN @pages p ON p.Slug = s.Slug JOIN dbo.PageSection x ON x.FeaturePageId = p.Id AND x.PageTitle = s.Title AND x.IsDeleted = 0;

/* ---------- Fields (all read-only; names match the API's JSON, any case) ---------- */
DECLARE @f TABLE (Slug nvarchar(256), Section nvarchar(256), EntityFieldName nvarchar(256), FieldName nvarchar(256), FieldType int, DisplayOrder int, Row int, Width int, Options nvarchar(max) NULL);
INSERT @f VALUES
 -- Heatmap: date, count, words (in that order; the web reads the first three values)
 ('availability/forecast','Heatmap calendar','Date',     'Date',     2, 1, 1, 12, NULL),
 ('availability/forecast','Heatmap calendar','Bookings', 'Bookings', 2, 2, 1, 12, NULL),
 ('availability/forecast','Heatmap calendar','Label',    'Day',      2, 3, 1, 12, NULL),
 -- Forecast: the message first, so a missing forecast says why; the numbers show a dash when there is none
 ('availability/forecast','Booking forecast (estimate)','Message',                   'Estimate',                       2, 1, 1, 12, NULL),
 ('availability/forecast','Booking forecast (estimate)','ExpectedNextFourWeeks',     'Expected, next 4 weeks',         2, 2, 2, 6,  NULL),
 ('availability/forecast','Booking forecast (estimate)','AlreadyBookedNextFourWeeks','Already booked, next 4 weeks',   2, 3, 2, 6,  NULL),
 ('availability/forecast','Booking forecast (estimate)','ExpectedPerWeek',           'Expected per week',              2, 4, 3, 6,  NULL),
 ('availability/forecast','Booking forecast (estimate)','BasedOnBookings',           'Bookings it is based on',        2, 5, 3, 6,  NULL),
 ('availability/forecast','Booking forecast (estimate)','Scope',                     'For',                            2, 6, 4, 6,  NULL),
 ('availability/forecast','Booking forecast (estimate)','Method',                    'Method',                         2, 7, 4, 6,  NULL),
 -- Popularity
 ('availability/forecast','Event popularity','EventName', 'Event',        2, 1, 1, 12, NULL),
 ('availability/forecast','Event popularity','Bookings',  'Bookings',     2, 2, 2, 6,  NULL),
 ('availability/forecast','Event popularity','Percent',   'Share (%)',    2, 3, 2, 6,  NULL),
 -- Event details
 ('availability/bookings/{id}','Event details','EventName',   'Event',      2, 1, 1, 12, NULL),
 ('availability/bookings/{id}','Event details','Status',      'Status',     2, 2, 2, 6,  @BookingStatus),
 ('availability/bookings/{id}','Event details','BookingDate', 'Date',       7, 3, 2, 6,  NULL),
 ('availability/bookings/{id}','Event details','TimeSlot',    'Time',       2, 4, 3, 6,  NULL),
 ('availability/bookings/{id}','Event details','Amount',      'Amount',     41, 5, 3, 6, NULL),
 ('availability/bookings/{id}','Event details','ApartmentName','Apartment', 2, 6, 4, 12, NULL),
 ('availability/bookings/{id}','Event details','Address',     'Address',    2, 7, 5, 12, NULL),
 ('availability/bookings/{id}','Event details','BrandName',   'Brand',      2, 8, 6, 12, NULL),
 ('availability/bookings/{id}','Event details','CampaignNotes','Notes',     2, 9, 7, 12, NULL),
 ('availability/bookings/{id}','Forecast (estimate)','Message',                   'Estimate',                     2, 1, 1, 12, NULL),
 ('availability/bookings/{id}','Forecast (estimate)','ExpectedNextFourWeeks',     'Expected, next 4 weeks',       2, 2, 2, 6,  NULL),
 ('availability/bookings/{id}','Forecast (estimate)','AlreadyBookedNextFourWeeks','Already booked, next 4 weeks', 2, 3, 2, 6,  NULL),
 -- Admin list: event as the card title, then when, who, how much; the status as a badge
 ('admin/bookings','Bookings','EventName',    'Event',     2, 1, 1, 12, NULL),
 ('admin/bookings','Bookings','BookingDate',  'Date',      7, 2, 2, 6,  NULL),
 ('admin/bookings','Bookings','TimeSlot',     'Time',      2, 3, 3, 6,  NULL),
 ('admin/bookings','Bookings','BrandName',    'Brand',     2, 4, 4, 6,  NULL),
 ('admin/bookings','Bookings','ApartmentName','Apartment', 2, 5, 5, 6,  NULL),
 ('admin/bookings','Bookings','Partner',      'Partner',   2, 6, 6, 6,  NULL),
 ('admin/bookings','Bookings','Amount',       'Amount',    41, 7, 7, 6, NULL),
 ('admin/bookings','Bookings','Status',       'Status',    2, 8, 8, 6,  @BookingStatus);
INSERT dbo.PageField (PageSectionId, FieldName, FieldType, EntityFieldName, OptionsJson, DisplayOrder, IsRequired, IsVisible, IsReadOnly, Row, Width, IsActive, IsDeleted, CreatedAt)
SELECT s.Id, f.FieldName, f.FieldType, f.EntityFieldName, f.Options, f.DisplayOrder, 0, 1, 1, f.Row, f.Width, 1, 0, @Now
FROM @f f JOIN @sections s ON s.Slug = f.Slug AND s.Title = f.Section
WHERE NOT EXISTS (SELECT 1 FROM dbo.PageField x WHERE x.PageSectionId = s.Id AND x.EntityFieldName = f.EntityFieldName AND x.IsDeleted = 0);

/* ---------- 2. A tap on a booking in the Apartment Partner's list opens its details ---------- */
UPDATE dbo.PageSection
SET WorkflowJson = JSON_MODIFY(WorkflowJson, '$.events.OnRowClick', JSON_QUERY(N'[{"action":"navigate","route":"availability/bookings/{{Row.id}}"}]')), ModifiedAt = @Now
WHERE FeaturePageId = @BookingsPage AND PageTitle = 'Bookings' AND IsDeleted = 0 AND ISJSON(WorkflowJson) = 1 AND JSON_QUERY(WorkflowJson, '$.events.OnRowClick') IS NULL;

/* ---------- Access (view): Apartment Partner and Admin, unless a row already covers the feature or the page ---------- */
INSERT dbo.ProductRoleAccess (ProductRoleId, ProductFeatureId, FeaturePageId, CanEdit, CreatedAt)
SELECT r.RoleId, p.FeatureId, p.Id, 0, @Now
FROM (VALUES (@ApartmentRole, 'availability/forecast'), (@ApartmentRole, 'availability/bookings/{id}'),
             (@AdminRole,     'availability/forecast'), (@AdminRole,     'availability/bookings/{id}'), (@AdminRole, 'admin/bookings')) r(RoleId, Slug)
JOIN @pages p ON p.Slug = r.Slug
WHERE NOT EXISTS (SELECT 1 FROM dbo.ProductRoleAccess x WHERE x.ProductRoleId = r.RoleId AND x.ProductFeatureId = p.FeatureId
                  AND (x.FeaturePageId IS NULL OR x.FeaturePageId = 0 OR x.FeaturePageId = p.Id));

/* ---------- 4. Menus: copied from the neighbouring item, so the same platforms and parent ---------- */
INSERT dbo.ProductNavigation (ProductId, Platform, ParentId, NavigationType, NavigationGroup, Name, Icon, Route, DisplayOrder, IsVisible, IsActive,
                              ProductFeatureId, FeaturePageId, CreatedAt, IsDeleted)
SELECT @ProductId, h.Platform, h.ParentId, h.NavigationType, h.NavigationGroup, N'Forecast', N'chart-line', 'availability/forecast', h.DisplayOrder + 1, 1, 1,
       @BookingsFeature, (SELECT Id FROM @pages WHERE Slug = 'availability/forecast'), @Now, 0
FROM dbo.ProductNavigation h
WHERE h.ProductId = @ProductId AND h.Route = 'availability/bookings' AND h.NavigationType = 2 AND h.IsDeleted = 0
  AND NOT EXISTS (SELECT 1 FROM dbo.ProductNavigation x WHERE x.ProductId = @ProductId AND x.Platform = h.Platform AND x.Route = 'availability/forecast' AND x.IsDeleted = 0);
INSERT dbo.ProductNavigation (ProductId, Platform, ParentId, NavigationType, NavigationGroup, Name, Icon, Route, DisplayOrder, IsVisible, IsActive,
                              ProductFeatureId, FeaturePageId, CreatedAt, IsDeleted)
SELECT @ProductId, h.Platform, h.ParentId, h.NavigationType, h.NavigationGroup, N'All bookings', N'calendar-check', 'admin/bookings', h.DisplayOrder + 1, 1, 1,
       @AdminFeature, (SELECT Id FROM @pages WHERE Slug = 'admin/bookings'), @Now, 0
FROM dbo.ProductNavigation h
WHERE h.ProductId = @ProductId AND h.Route = 'admin/approvals' AND h.NavigationType = 2 AND h.IsDeleted = 0
  AND NOT EXISTS (SELECT 1 FROM dbo.ProductNavigation x WHERE x.ProductId = @ProductId AND x.Platform = h.Platform AND x.Route = 'admin/bookings' AND x.IsDeleted = 0);

COMMIT;

SELECT p.Slug, s.PageTitle, s.LayoutTemplate, COUNT(fd.Id) AS Fields
FROM dbo.FeaturePage p JOIN dbo.PageSection s ON s.FeaturePageId = p.Id AND s.IsDeleted = 0
LEFT JOIN dbo.PageField fd ON fd.PageSectionId = s.Id AND fd.IsDeleted = 0
WHERE p.IsDeleted = 0 AND p.Slug IN ('availability/forecast', 'availability/bookings/{id}', 'admin/bookings')
GROUP BY p.Slug, s.PageTitle, s.LayoutTemplate, s.DisplayOrder ORDER BY p.Slug, s.DisplayOrder;

/* ---------- Undo (run by hand) ----------
BEGIN TRAN;
DECLARE @Pg TABLE (Id int);
INSERT @Pg SELECT p.Id FROM dbo.FeaturePage p JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId JOIN dbo.Product pr ON pr.Id = f.ProductId
           WHERE pr.Code = 'KONNET' AND p.IsDeleted = 0 AND p.Slug IN ('availability/forecast', 'availability/bookings/{id}', 'admin/bookings');
UPDATE dbo.ProductNavigation SET IsDeleted = 1 WHERE FeaturePageId IN (SELECT Id FROM @Pg);
DELETE dbo.ProductRoleAccess WHERE FeaturePageId IN (SELECT Id FROM @Pg);
UPDATE dbo.PageField SET IsDeleted = 1 WHERE PageSectionId IN (SELECT Id FROM dbo.PageSection WHERE FeaturePageId IN (SELECT Id FROM @Pg));
UPDATE dbo.PageSection SET IsDeleted = 1 WHERE FeaturePageId IN (SELECT Id FROM @Pg);
UPDATE dbo.FeaturePage SET IsDeleted = 1 WHERE Id IN (SELECT Id FROM @Pg);
UPDATE s SET s.WorkflowJson = JSON_MODIFY(s.WorkflowJson, '$.events.OnRowClick', NULL), s.ModifiedAt = SYSDATETIMEOFFSET()
FROM dbo.PageSection s JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId JOIN dbo.Product pr ON pr.Id = f.ProductId
WHERE pr.Code = 'KONNET' AND p.Slug = 'availability/bookings' AND s.PageTitle = 'Bookings' AND s.IsDeleted = 0
  AND JSON_VALUE(s.WorkflowJson, '$.events.OnRowClick[0].route') = 'availability/bookings/{{Row.id}}';
COMMIT;
*/

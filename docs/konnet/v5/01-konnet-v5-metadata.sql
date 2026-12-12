/* Konnet v5 draft metadata (PlatformDB). Fixes the gaps found in snapshot v4 so the app can render the partner
   roles from the runtime snapshot. Changes only Studio (draft) rows: v4 (snapshot 5) is not touched, and nothing is
   published. Publish Konnet afterwards to get v5; org 1 stays on v4 until its pin is moved.

   Needs the API changes of the same PR (role landing routes, options/optionsSource, lookups, home endpoints).
   Idempotent: rows are matched by natural keys (feature code, page slug, section title, entity field name,
   menu route, role key), so a rerun changes nothing. No ids are hardcoded. One transaction; it aborts with no
   change if KONNET, a feature, a page or a role it needs is missing. Nothing is deleted; existing rows are only
   updated where noted below. Undo with 02-konnet-v5-revert.sql.

   What it does
   1. Partner Home feature (code partner-home) with two pages:
        home/field-partner     today's progress, next task, today's tasks, upcoming tasks, my apartments, actions
        home/apartment-partner summary, my apartments with listing state, upcoming bookings, actions
      Each section loads from GET /api/product/konnet/home/{field-partner|apartment-partner} (section WorkflowJson,
      OnLoad callApi with resultPath). Mobile "Home" menus under the Field Partner and Apartment Partner categories.
   2. Role access: FieldPartner -> home/field-partner, ApartmentPartner -> home/apartment-partner (view).
   3. Role landing routes in Product.WorkflowJson.roleLandingRoutes (other keys kept):
        Admin admin/dashboard, FieldPartner home/field-partner, ApartmentPartner home/apartment-partner,
        BrandPartner brand/dashboard. The runtime sends each user to their role's page; a user with no role yet
        still gets the product landing route onboarding/role.
   4. Onboarding: role choice values are role keys (FieldPartner, ApartmentPartner, BrandPartner) bound to RoleKey;
      mobile/otp/profile/documents get SaveConfigJson for the Platform onboarding and FieldPartner/me endpoints;
      every onboarding page gets routeRules for where to go next (after OTP: profile for a new field partner,
      otherwise the runtime landing route, which is now the role's home).
   5. UserDetail entity meta model (PlatformDb) with its columns, for the onboarding pages that name it.
   6. Options: dropdowns that pick a record use lookups (apartments, fieldpartners, brands, events); the three
      Add Apartment MultiSelects get fixed lists (PLACEHOLDER LISTS: adjust the wording before publishing).
   7. List pages load the caller's own rows: My Tasks -> partnertask/mine, My Apartments -> apartments/mine,
      Available Bookings and Brand Dashboard -> booking/mine, Promote Brand -> apartments/listed.
   8. Admin dashboard counts and map load from /api/product/konnet/home/admin.
   Section WorkflowJson is only written where it is empty, so hand edits are never overwritten (PRINTed). */
SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;

DECLARE @ProductId int = (SELECT Id FROM dbo.Product WHERE Code = 'KONNET' AND IsDeleted = 0);
IF @ProductId IS NULL THROW 50001, 'No live product with code KONNET', 1;
DECLARE @Now datetimeoffset = SYSDATETIMEOFFSET();

BEGIN TRAN;

/* ---------- 0. Resolve what already exists ---------- */
DECLARE @feat TABLE (Code nvarchar(256) PRIMARY KEY, Id int NULL);
INSERT @feat (Code) VALUES ('onboarding'),('admin-dashboard'),('partner-tasks'),('apartment-management'),
                           ('apartment-listings'),('availability'),('brand-partner'),('brand-promotion');
UPDATE x SET x.Id = f.Id FROM @feat x JOIN dbo.ProductFeature f ON f.FeatureCode = x.Code AND f.ProductId = @ProductId AND f.IsDeleted = 0;
IF EXISTS (SELECT 1 FROM @feat WHERE Id IS NULL) THROW 50002, 'A Konnet feature code is missing (run konnet-studio-data.sql first)', 1;

DECLARE @pages TABLE (Slug nvarchar(256) PRIMARY KEY, Id int NULL);
INSERT @pages (Slug) VALUES ('onboarding/role'),('onboarding/mobile'),('onboarding/otp'),('onboarding/profile'),('onboarding/documents'),
  ('admin/dashboard'),('tasks'),('tasks/add'),('apartments/add'),('apartments'),('availability'),('availability/bookings'),
  ('brand/dashboard'),('promote'),('promote/book'),('promote/post');
UPDATE x SET x.Id = pg.Id
FROM @pages x
JOIN dbo.FeaturePage pg ON pg.Slug = x.Slug AND pg.IsDeleted = 0
JOIN dbo.ProductFeature f ON f.Id = pg.ProductFeatureId AND f.ProductId = @ProductId AND f.IsDeleted = 0;
IF EXISTS (SELECT 1 FROM @pages WHERE Id IS NULL) THROW 50003, 'A Konnet page slug is missing', 1;

DECLARE @roles TABLE (RoleKey nvarchar(100) PRIMARY KEY, Id int NULL);
INSERT @roles (RoleKey) VALUES ('Admin'),('FieldPartner'),('ApartmentPartner'),('BrandPartner');
UPDATE x SET x.Id = r.Id FROM @roles x JOIN dbo.ProductRole r ON r.RoleKey = x.RoleKey AND r.ProductId = @ProductId AND r.IsDeleted = 0;
IF EXISTS (SELECT 1 FROM @roles WHERE Id IS NULL) THROW 50004, 'A Konnet role is missing (run 02-konnet-roles.sql first)', 1;

DECLARE @Product nvarchar(max) = (SELECT WorkflowJson FROM dbo.Product WHERE Id = @ProductId);
IF NULLIF(LTRIM(@Product), '') IS NOT NULL AND ISJSON(@Product) = 0 THROW 50005, 'Product.WorkflowJson is not valid JSON', 1;

/* ---------- 1. Partner Home feature, pages, sections, fields ---------- */
IF NOT EXISTS (SELECT 1 FROM dbo.ProductFeature WHERE ProductId = @ProductId AND FeatureCode = 'partner-home' AND IsDeleted = 0)
  INSERT dbo.ProductFeature (ProductId, FeatureName, FeatureMenu, Description, FeatureCode, FeatureType, DefaultRoute, DefaultPageId,
                             IsCustomizable, FeatureOrder, HasFeatureMenu, IsActive, IsDeleted, CreatedAt)
  VALUES (@ProductId, 'Partner Home', 'Home', 'Home page of each partner role, shown after sign-in', 'partner-home', 'Form', NULL, 0,
          0, 0, 0, 1, 0, @Now);
DECLARE @HomeFeatureId int = (SELECT Id FROM dbo.ProductFeature WHERE ProductId = @ProductId AND FeatureCode = 'partner-home' AND IsDeleted = 0);

DECLARE @newPages TABLE (Slug nvarchar(256), Title nvarchar(256), EntityName nvarchar(256), Description nvarchar(1000), DisplayOrder int);
INSERT @newPages VALUES
 ('home/field-partner',     'Home', 'PartnerTask',           'Field partner home: today''s progress, next task, my tasks, my apartments', 1),
 ('home/apartment-partner', 'Home', 'ApartmentAvailability', 'Apartment partner home: my apartments, listing state, upcoming bookings',  2);

INSERT dbo.FeaturePage (ProductFeatureId, Slug, PageTitle, Description, EntityName, DisplayOrder, IsVisible, IsPublic, ShowInMenu,
                        RequiresApproval, IsEditableInStage, IsActive, IsDeleted, CreatedAt)
SELECT @HomeFeatureId, n.Slug, n.Title, n.Description, n.EntityName, n.DisplayOrder, 1, 0, 1, 0, 0, 1, 0, @Now
FROM @newPages n
WHERE NOT EXISTS (SELECT 1 FROM dbo.FeaturePage pg WHERE pg.ProductFeatureId = @HomeFeatureId AND pg.Slug = n.Slug AND pg.IsDeleted = 0);

INSERT @pages (Slug, Id)
SELECT pg.Slug, pg.Id FROM dbo.FeaturePage pg WHERE pg.ProductFeatureId = @HomeFeatureId AND pg.IsDeleted = 0 AND pg.Slug IN ('home/field-partner','home/apartment-partner');
IF (SELECT COUNT(*) FROM @pages WHERE Slug LIKE 'home/%') <> 2 THROW 50006, 'Home pages were not created', 1;

UPDATE dbo.ProductFeature
SET DefaultPageId = (SELECT Id FROM @pages WHERE Slug = 'home/field-partner'), DefaultRoute = 'home/field-partner', ModifiedAt = @Now
WHERE Id = @HomeFeatureId AND (DefaultPageId <> (SELECT Id FROM @pages WHERE Slug = 'home/field-partner') OR DefaultRoute IS NULL);

/* Sections of the home pages. ResultPath: the property of the home endpoint's response the section shows. */
DECLARE @newSections TABLE (Slug nvarchar(256), Title nvarchar(256), EntityName nvarchar(256), DisplayOrder int, Url nvarchar(400) NULL, ResultPath nvarchar(100) NULL, BindAs nvarchar(20) NULL);
INSERT @newSections VALUES
 ('home/field-partner', 'Today''s progress', 'PartnerTask', 1, '/api/product/konnet/home/field-partner', 'todayProgress', 'object'),
 ('home/field-partner', 'Next task',         'PartnerTask', 2, '/api/product/konnet/home/field-partner', 'nextTask',      'object'),
 ('home/field-partner', 'My tasks',          'PartnerTask', 3, '/api/product/konnet/home/field-partner', 'myTasks',       'list'),
 ('home/field-partner', 'Upcoming tasks',    'PartnerTask', 4, '/api/product/konnet/home/field-partner', 'upcomingTasks', 'list'),
 ('home/field-partner', 'My apartments',     'Apartments',  5, '/api/product/konnet/home/field-partner', 'myApartments',  'list'),
 ('home/field-partner', 'Quick actions',     'PartnerTask', 6, NULL, NULL, NULL),
 ('home/apartment-partner', 'Summary',           'ApartmentAvailability', 1, '/api/product/konnet/home/apartment-partner', 'summary',          'object'),
 ('home/apartment-partner', 'My apartments',     'Apartments',            2, '/api/product/konnet/home/apartment-partner', 'myApartments',     'list'),
 ('home/apartment-partner', 'Upcoming bookings', 'Booking',               3, '/api/product/konnet/home/apartment-partner', 'upcomingBookings', 'list'),
 ('home/apartment-partner', 'Quick actions',     'ApartmentAvailability', 4, NULL, NULL, NULL);

INSERT dbo.PageSection (FeaturePageId, PageTitle, EntityName, DisplayOrder, IsVisible, IsPublic, IsActive, IsDeleted, CreatedAt, WorkflowJson)
SELECT p.Id, s.Title, s.EntityName, s.DisplayOrder, 1, 0, 1, 0, @Now,
       CASE WHEN s.Url IS NULL THEN NULL ELSE
         N'{"events":{"OnLoad":[{"action":"callApi","url":"' + s.Url + N'","httpMethod":"GET","resultPath":"' + s.ResultPath + N'","bindAs":"' + s.BindAs + N'"}]}}' END
FROM @newSections s JOIN @pages p ON p.Slug = s.Slug
WHERE NOT EXISTS (SELECT 1 FROM dbo.PageSection x WHERE x.FeaturePageId = p.Id AND x.PageTitle = s.Title AND x.IsDeleted = 0);

/* Fields. Type ids are PageFieldType: 1 TextBox, 2 Label, 7 Date, 8 Time, 19 ToggleSwitch, 41 Currency, 47 ProgressBar, 60 Button.
   EntityFieldName is the response property (binding is case-insensitive against the camelCase JSON).
   A Button's Value is the route it opens. All read-only. Row groups fields on one line (widths add up to 12). */
DECLARE @newFields TABLE (Slug nvarchar(256), Section nvarchar(256), EntityFieldName nvarchar(256), FieldName nvarchar(256), FieldType int, Value nvarchar(400) NULL, DisplayOrder int, Width int, Row int);
INSERT @newFields VALUES
 ('home/field-partner','Today''s progress','Completed',     'Completed',        2, NULL, 1, 6, 1),
 ('home/field-partner','Today''s progress','Total',         'Tasks today',      2, NULL, 2, 6, 1),
 ('home/field-partner','Today''s progress','Percent',       'Progress',        47, NULL, 3, 12, 2),
 ('home/field-partner','Next task','Title',                 'Task',             2, NULL, 1, 12, 1),
 ('home/field-partner','Next task','Location',              'Location',         2, NULL, 2, 12, 2),
 ('home/field-partner','Next task','ScheduledDate',         'Date',             7, NULL, 3, 6, 3),
 ('home/field-partner','Next task','StartTime',             'Start',            8, NULL, 4, 6, 3),
 ('home/field-partner','Next task','Status',                'Status',           2, NULL, 5, 12, 4),
 ('home/field-partner','My tasks','Title',                  'Task',             2, NULL, 1, 6, 1),
 ('home/field-partner','My tasks','Location',               'Location',         2, NULL, 2, 6, 1),
 ('home/field-partner','My tasks','StartTime',              'Start',            8, NULL, 3, 6, 2),
 ('home/field-partner','My tasks','Status',                 'Status',           2, NULL, 4, 6, 2),
 ('home/field-partner','Upcoming tasks','Title',            'Task',             2, NULL, 1, 6, 1),
 ('home/field-partner','Upcoming tasks','ScheduledDate',    'Date',             7, NULL, 2, 6, 1),
 ('home/field-partner','Upcoming tasks','Location',         'Location',         2, NULL, 3, 12, 2),
 ('home/field-partner','My apartments','ApartmentName',     'Apartment',        2, NULL, 1, 6, 1),
 ('home/field-partner','My apartments','City',              'City',             2, NULL, 2, 3, 1),
 ('home/field-partner','My apartments','IsListingEnabled',  'Listed',          19, NULL, 3, 3, 1),
 ('home/field-partner','Quick actions','AddApartment',      'Add apartment',   60, 'apartments/add', 1, 6, 1),
 ('home/field-partner','Quick actions','AllTasks',          'All tasks',       60, 'tasks',          2, 6, 1),
 ('home/apartment-partner','Summary','Apartments',          'My apartments',    2, NULL, 1, 6, 1),
 ('home/apartment-partner','Summary','Listed',              'Listed for booking',2, NULL, 2, 6, 1),
 ('home/apartment-partner','Summary','UpcomingBookings',    'Upcoming bookings',2, NULL, 3, 6, 2),
 ('home/apartment-partner','Summary','PendingBookings',     'Pending',          2, NULL, 4, 6, 2),
 ('home/apartment-partner','Summary','UpcomingAmount',      'Upcoming amount', 41, NULL, 5, 12, 3),
 ('home/apartment-partner','My apartments','ApartmentName', 'Apartment',        2, NULL, 1, 6, 1),
 ('home/apartment-partner','My apartments','City',          'City',             2, NULL, 2, 3, 1),
 ('home/apartment-partner','My apartments','IsListingEnabled','Listed',        19, NULL, 3, 3, 1),
 ('home/apartment-partner','My apartments','ValidTo',       'Listed until',     7, NULL, 4, 12, 2),
 ('home/apartment-partner','Upcoming bookings','BookingDate','Date',            7, NULL, 1, 4, 1),
 ('home/apartment-partner','Upcoming bookings','TimeSlot',  'Time',             2, NULL, 2, 4, 1),
 ('home/apartment-partner','Upcoming bookings','Status',    'Status',           2, NULL, 3, 4, 1),
 ('home/apartment-partner','Upcoming bookings','ApartmentName','Apartment',     2, NULL, 4, 6, 2),
 ('home/apartment-partner','Upcoming bookings','BrandName', 'Brand',            2, NULL, 5, 6, 2),
 ('home/apartment-partner','Upcoming bookings','EventName', 'Event',            2, NULL, 6, 6, 3),
 ('home/apartment-partner','Upcoming bookings','Amount',    'Amount',          41, NULL, 7, 6, 3),
 ('home/apartment-partner','Quick actions','EnableListing', 'Enable listing',  60, 'availability',          1, 6, 1),
 ('home/apartment-partner','Quick actions','AllBookings',   'All bookings',    60, 'availability/bookings', 2, 6, 1);

INSERT dbo.PageField (PageSectionId, FieldName, FieldType, EntityFieldName, Value, DisplayOrder, IsRequired, IsVisible, IsReadOnly, Row, Width, IsActive, IsDeleted, CreatedAt)
SELECT s.Id, f.FieldName, f.FieldType, f.EntityFieldName, f.Value, f.DisplayOrder, 0, 1, 1, f.Row, f.Width, 1, 0, @Now
FROM @newFields f
JOIN @pages p ON p.Slug = f.Slug
JOIN dbo.PageSection s ON s.FeaturePageId = p.Id AND s.PageTitle = f.Section AND s.IsDeleted = 0
WHERE NOT EXISTS (SELECT 1 FROM dbo.PageField x WHERE x.PageSectionId = s.Id AND x.EntityFieldName = f.EntityFieldName AND x.IsDeleted = 0);

/* Layout of home fields created by an earlier run (each field had its own row, so stat tiles stacked):
   fields that belong together share a row, as Admin's partner counts do. */
UPDATE fd SET fd.Row = f.Row, fd.Width = f.Width, fd.ModifiedAt = @Now
FROM @newFields f
JOIN @pages p ON p.Slug = f.Slug
JOIN dbo.PageSection s ON s.FeaturePageId = p.Id AND s.PageTitle = f.Section AND s.IsDeleted = 0
JOIN dbo.PageField fd ON fd.PageSectionId = s.Id AND fd.EntityFieldName = f.EntityFieldName AND fd.IsDeleted = 0
WHERE ISNULL(fd.Row, -1) <> f.Row OR ISNULL(fd.Width, -1) <> f.Width;

/* Mobile menus "Home", first under each partner category. Platform 3 = Mobile, NavigationType 2 = Menu. */
DECLARE @menus TABLE (Category nvarchar(256), Route nvarchar(256));
INSERT @menus VALUES ('Field Partner','home/field-partner'), ('Apartment Partner','home/apartment-partner');
IF EXISTS (SELECT 1 FROM @menus m WHERE NOT EXISTS (SELECT 1 FROM dbo.ProductNavigation c WHERE c.ProductId = @ProductId AND c.Name = m.Category AND c.NavigationType = 1 AND c.IsDeleted = 0))
  THROW 50007, 'A partner menu category (Field Partner / Apartment Partner) is missing', 1;

INSERT dbo.ProductNavigation (ProductId, Platform, ParentId, NavigationType, NavigationGroup, Name, Icon, Route, DisplayOrder, IsVisible, IsActive,
                              ProductFeatureId, FeaturePageId, IsDeleted, CreatedAt)
SELECT @ProductId, c.Platform, c.Id, 2, c.NavigationGroup, 'Home', 'home', m.Route, 0, 1, 1, @HomeFeatureId, p.Id, 0, @Now
FROM @menus m
JOIN dbo.ProductNavigation c ON c.ProductId = @ProductId AND c.Name = m.Category AND c.NavigationType = 1 AND c.IsDeleted = 0
JOIN @pages p ON p.Slug = m.Route
WHERE NOT EXISTS (SELECT 1 FROM dbo.ProductNavigation x WHERE x.ProductId = @ProductId AND x.Route = m.Route AND x.NavigationType = 2 AND x.IsDeleted = 0);

/* ---------- 2. Role access to the home pages (view only) ---------- */
DECLARE @access TABLE (RoleKey nvarchar(100), Slug nvarchar(256));
INSERT @access VALUES ('FieldPartner','home/field-partner'), ('ApartmentPartner','home/apartment-partner');
INSERT dbo.ProductRoleAccess (ProductRoleId, ProductFeatureId, FeaturePageId, CanEdit, CreatedAt)
SELECT r.Id, @HomeFeatureId, p.Id, 0, @Now
FROM @access a JOIN @roles r ON r.RoleKey = a.RoleKey JOIN @pages p ON p.Slug = a.Slug
WHERE NOT EXISTS (SELECT 1 FROM dbo.ProductRoleAccess x WHERE x.ProductRoleId = r.Id AND x.ProductFeatureId = @HomeFeatureId AND x.FeaturePageId = p.Id);

/* ---------- 3. Role landing routes (Product.WorkflowJson.roleLandingRoutes; other keys kept) ---------- */
DECLARE @RoleLanding nvarchar(max) = N'{"Admin":"admin/dashboard","FieldPartner":"home/field-partner","ApartmentPartner":"home/apartment-partner","BrandPartner":"brand/dashboard"}';
UPDATE dbo.Product
SET WorkflowJson = JSON_MODIFY(ISNULL(NULLIF(LTRIM(WorkflowJson), ''), N'{}'), '$.roleLandingRoutes', JSON_QUERY(@RoleLanding)), ModifiedAt = @Now
WHERE Id = @ProductId
  AND ISNULL(JSON_QUERY(NULLIF(LTRIM(WorkflowJson), ''), '$.roleLandingRoutes'), N'') <> @RoleLanding;

/* ---------- 4. Onboarding flow ---------- */
-- Role choice: values are role keys, bound to RoleKey (what otp/verify takes). Matches RoleId too, for the first run.
UPDATE fd SET fd.EntityFieldName = 'RoleKey',
              fd.OptionsJson = N'[{"value":"FieldPartner","text":"Field Partner"},{"value":"ApartmentPartner","text":"Apartment Partner"},{"value":"BrandPartner","text":"Brand Partner"}]',
              fd.ModifiedAt = @Now
FROM dbo.PageField fd JOIN dbo.PageSection s ON s.Id = fd.PageSectionId AND s.IsDeleted = 0
WHERE s.FeaturePageId = (SELECT Id FROM @pages WHERE Slug = 'onboarding/role') AND fd.IsDeleted = 0
  AND fd.EntityFieldName IN ('RoleId','RoleKey')
  AND (fd.EntityFieldName <> 'RoleKey' OR ISNULL(fd.OptionsJson, '') NOT LIKE '%"value":"FieldPartner"%');

-- OTP field binds to Code, the name otp/verify takes. Matches Otp too, for the first run.
UPDATE fd SET fd.EntityFieldName = 'Code', fd.ModifiedAt = @Now
FROM dbo.PageField fd JOIN dbo.PageSection s ON s.Id = fd.PageSectionId AND s.IsDeleted = 0
WHERE s.FeaturePageId = (SELECT Id FROM @pages WHERE Slug = 'onboarding/otp') AND fd.IsDeleted = 0 AND fd.EntityFieldName = 'Otp';

/* Page save and routing. Session.* values live in the app between screens; Result is the save response;
   Runtime.landingRoute is the landing route of the runtime context fetched again after sign-in (reloadRuntimeContext). */
DECLARE @onb TABLE (Slug nvarchar(256), SaveConfigJson nvarchar(max) NULL, WorkflowJson nvarchar(max));
INSERT @onb VALUES
 ('onboarding/role', NULL,
  N'{"stage":"onboarding","events":{"OnSave":[{"action":"validatePage"},{"action":"setValue","target":"Session.RoleKey","value":"{{Fields.RoleKey}}"},{"action":"evaluateRouting"}]},"routeRules":[{"when":"true","route":"onboarding/mobile"}]}'),
 ('onboarding/mobile',
  N'{"mode":"external","api":"platform","url":"/api/platform/onboarding/otp/send","httpMethod":"POST","payloadSource":"page","payloadMap":{"phoneNumber":"PhoneNumber"}}',
  N'{"stage":"onboarding","events":{"OnSave":[{"action":"validatePage"},{"action":"save"},{"action":"setValue","target":"Session.PhoneNumber","value":"{{Fields.PhoneNumber}}"},{"action":"evaluateRouting"}]},"routeRules":[{"when":"true","route":"onboarding/otp"}]}'),
 ('onboarding/otp',
  N'{"mode":"external","api":"platform","url":"/api/platform/onboarding/otp/verify","httpMethod":"POST","payloadSource":"page","payloadMap":{"phoneNumber":"{{Session.PhoneNumber}}","code":"Code","productId":"{{Product.ProductId}}","roleKey":"{{Session.RoleKey}}"}}',
  N'{"stage":"onboarding","events":{"OnSave":[{"action":"validatePage"},{"action":"save"},{"action":"setValue","target":"Session.Token","value":"{{Result.token}}"},{"action":"setValue","target":"Session.RefreshToken","value":"{{Result.refreshToken}}"},{"action":"reloadRuntimeContext"},{"action":"evaluateRouting"}]},"routeRules":[{"when":"{{Result.isNewUser}} == true && {{Result.roleKey}} == ''FieldPartner''","route":"onboarding/profile"},{"when":"true","route":"{{Runtime.landingRoute}}"}]}'),
 ('onboarding/profile',
  N'{"mode":"internal","url":"/api/product/fieldpartner/me","httpMethod":"PATCH","payloadSource":"page","payloadMap":{"VehicleType":"VehicleType","City":"City"}}',
  N'{"stage":"onboarding","events":{"OnSave":[{"action":"validatePage"},{"action":"save"},{"action":"evaluateRouting"}]},"routeRules":[{"when":"true","route":"onboarding/documents"}]}'),
 ('onboarding/documents',
  N'{"mode":"internal","url":"/api/product/fieldpartner/me","httpMethod":"PATCH","payloadSource":"page","payloadMap":{"DrivingLicense":"DrivingLicense"}}',
  N'{"stage":"onboarding","events":{"OnSave":[{"action":"validatePage"},{"action":"save"},{"action":"evaluateRouting"}]},"routeRules":[{"when":"true","route":"{{Runtime.landingRoute}}"}]}');

UPDATE pg SET pg.SaveConfigJson = o.SaveConfigJson, pg.WorkflowJson = o.WorkflowJson, pg.ModifiedAt = @Now
FROM dbo.FeaturePage pg JOIN @pages p ON p.Id = pg.Id JOIN @onb o ON o.Slug = p.Slug
WHERE ISNULL(pg.SaveConfigJson, N'') <> ISNULL(o.SaveConfigJson, N'') OR ISNULL(pg.WorkflowJson, N'') <> o.WorkflowJson;

/* ---------- 5. UserDetail entity (PlatformDb), for the onboarding pages ---------- */
IF NOT EXISTS (SELECT 1 FROM dbo.EntityMetaModel WHERE ProductId = @ProductId AND EntityName = 'UserDetail')
  INSERT dbo.EntityMetaModel (ProductId, FeatureId, PageID, SectionId, EntityName, TableName, DatabaseMarker, Description, PrimaryKey, CreatedAt)
  SELECT @ProductId, (SELECT Id FROM @feat WHERE Code = 'onboarding'), (SELECT Id FROM @pages WHERE Slug = 'onboarding/role'),
         ISNULL((SELECT TOP 1 s.Id FROM dbo.PageSection s WHERE s.FeaturePageId = (SELECT Id FROM @pages WHERE Slug = 'onboarding/role') AND s.IsDeleted = 0 ORDER BY s.DisplayOrder, s.Id), 0),
         'UserDetail', 'UserDetail', 'PlatformDb',
         'Platform user (sign-in account). Written by the Platform onboarding API, not by page saves. RoleKey and Code on the onboarding pages are request fields of otp/verify, not columns.',
         'Id', @Now;
DECLARE @UserEntityId int = (SELECT Id FROM dbo.EntityMetaModel WHERE ProductId = @ProductId AND EntityName = 'UserDetail');

DECLARE @props TABLE (PropertyName nvarchar(256), PropertyType nvarchar(100), IsRequired bit, MaxLength int NULL, ForeignKeyEntity nvarchar(256) NULL);
INSERT @props VALUES
 ('Id','int',1,NULL,NULL), ('OrganizationID','int',1,NULL,'Organization'), ('UserName','string',1,NULL,NULL),
 ('PhoneNumber','long',1,NULL,NULL), ('RoleId','int',1,NULL,'ProductRole'), ('IsActive','bool',1,NULL,NULL);
INSERT dbo.EntityPropertyMetaModel (ProductId, EntityMetaModelId, PropertyName, PropertyType, IsRequired, MaxLength, ForeignKeyEntity, CreatedAt)
SELECT @ProductId, @UserEntityId, x.PropertyName, x.PropertyType, x.IsRequired, x.MaxLength, x.ForeignKeyEntity, @Now
FROM @props x
WHERE NOT EXISTS (SELECT 1 FROM dbo.EntityPropertyMetaModel e WHERE e.EntityMetaModelId = @UserEntityId AND e.PropertyName = x.PropertyName);

/* ---------- 6. Options ---------- */
DECLARE @opts TABLE (Slug nvarchar(256), EntityFieldName nvarchar(256), OptionsJson nvarchar(max));
INSERT @opts VALUES
 ('tasks/add',     'FieldPartnerId', N'{"lookup":"fieldpartners"}'),
 ('tasks/add',     'ApartmentId',    N'{"lookup":"apartments"}'),
 ('availability',  'ApartmentId',    N'{"lookup":"apartments"}'),   -- an apartment partner gets only their own
 ('promote/book',  'BrandId',        N'{"lookup":"brands"}'),       -- a brand partner gets only their own
 ('promote/book',  'ApartmentId',    N'{"lookup":"apartments"}'),   -- a brand partner gets only listed ones
 ('promote/book',  'EventId',        N'{"lookup":"events"}'),
 ('promote/post',  'BrandId',        N'{"lookup":"brands"}'),
 -- PLACEHOLDER LISTS: adjust before publishing.
 ('apartments/add','SupportedEventTypes', N'["Product Sampling","Stall / Booth","Banner Display","Flyer Distribution","Weekend Event","Festival Event"]'),
 ('apartments/add','AllowedPromotions',   N'["Banners","Flyers","Stalls","Sampling","Digital Screens","Door-to-door"]'),
 ('apartments/add','AvailableAmenities',  N'["Clubhouse","Party Hall","Open Ground","Swimming Pool","Gym","Visitor Parking","Power Backup","Lift"]');

UPDATE fd SET fd.OptionsJson = o.OptionsJson, fd.ModifiedAt = @Now
FROM dbo.PageField fd
JOIN dbo.PageSection s ON s.Id = fd.PageSectionId AND s.IsDeleted = 0
JOIN @pages p ON p.Id = s.FeaturePageId
JOIN @opts o ON o.Slug = p.Slug AND o.EntityFieldName = fd.EntityFieldName
WHERE fd.IsDeleted = 0 AND ISNULL(fd.OptionsJson, N'') <> o.OptionsJson;

/* ---------- 7 and 8. Section data sources (only where the section has no WorkflowJson yet) ---------- */
DECLARE @src TABLE (Slug nvarchar(256), Section nvarchar(256), Url nvarchar(400), ResultPath nvarchar(100) NULL, BindAs nvarchar(20));
INSERT @src VALUES
 ('tasks',                 'Tasks',                  '/api/product/partnertask/mine',    NULL,            'list'),
 ('apartments',            'Apartments',             '/api/product/apartments/mine',     NULL,            'list'),
 ('availability/bookings', 'Bookings',               '/api/product/booking/mine',        NULL,            'list'),
 ('brand/dashboard',       'My bookings',            '/api/product/booking/mine',        NULL,            'list'),
 ('promote',               'Available apartments',   '/api/product/apartments/listed',   NULL,            'list'),
 ('admin/dashboard',       'Partner counts',         '/api/product/konnet/home/admin',   'counts',        'object'),
 ('admin/dashboard',       'Field partner activity', '/api/product/konnet/home/admin',   'liveLocations', 'list');

DECLARE @srcResolved TABLE (SectionId int, Json nvarchar(max), HasOther bit);
INSERT @srcResolved
SELECT s.Id,
       N'{"events":{"OnLoad":[{"action":"callApi","url":"' + x.Url + N'","httpMethod":"GET"'
         + CASE WHEN x.ResultPath IS NULL THEN N'' ELSE N',"resultPath":"' + x.ResultPath + N'"' END
         + N',"bindAs":"' + x.BindAs + N'"}]}}',
       CASE WHEN NULLIF(LTRIM(s.WorkflowJson), '') IS NULL THEN 0 ELSE 1 END
FROM @src x JOIN @pages p ON p.Slug = x.Slug
JOIN dbo.PageSection s ON s.FeaturePageId = p.Id AND s.PageTitle = x.Section AND s.IsDeleted = 0;

UPDATE s SET s.WorkflowJson = r.Json, s.ModifiedAt = @Now
FROM dbo.PageSection s JOIN @srcResolved r ON r.SectionId = s.Id
WHERE r.HasOther = 0;

DECLARE @skipped int = (SELECT COUNT(*) FROM @srcResolved r JOIN dbo.PageSection s ON s.Id = r.SectionId WHERE r.HasOther = 1 AND s.WorkflowJson <> r.Json);
IF @skipped > 0 PRINT CONCAT('Note: ', @skipped, ' section(s) already had other WorkflowJson and were left as they are.');
IF (SELECT COUNT(*) FROM @srcResolved) <> (SELECT COUNT(*) FROM @src) PRINT 'Note: some list sections were not found by title and got no data source.';

COMMIT;

/* What Konnet looks like now */
SELECT f.FeatureCode, pg.Slug, COUNT(DISTINCT s.Id) AS Sections, COUNT(fd.Id) AS Fields
FROM dbo.ProductFeature f
JOIN dbo.FeaturePage pg ON pg.ProductFeatureId = f.Id AND pg.IsDeleted = 0
LEFT JOIN dbo.PageSection s ON s.FeaturePageId = pg.Id AND s.IsDeleted = 0
LEFT JOIN dbo.PageField fd ON fd.PageSectionId = s.Id AND fd.IsDeleted = 0
WHERE f.ProductId = @ProductId AND f.FeatureCode = 'partner-home' AND f.IsDeleted = 0
GROUP BY f.FeatureCode, pg.Slug;

SELECT r.RoleKey, COUNT(a.Id) AS AccessRows, JSON_VALUE(p.WorkflowJson, '$.roleLandingRoutes.' + r.RoleKey) AS LandingRoute
FROM dbo.ProductRole r
JOIN dbo.Product p ON p.Id = r.ProductId
LEFT JOIN dbo.ProductRoleAccess a ON a.ProductRoleId = r.Id
WHERE r.ProductId = @ProductId AND r.IsDeleted = 0
GROUP BY r.RoleKey, r.DisplayOrder, p.WorkflowJson
ORDER BY r.DisplayOrder;

/* Konnet draft metadata (PlatformDB): Home screens, groups 2 and 3. Stacked on konnet-home-first-group.sql (run that first). Data only, draft rows only
   (nothing is published), idempotent, one transaction. NOT run on any database yet. Needs the Product API of this change deployed first, then publish Konnet.
   Same rule as group 1: each section calls its own OnLoad read API; the rules live in those APIs and return ready-to-draw rows; metadata holds the call,
   its parameters (e.g. days=14) and how to draw it. No Konnet code in dowhatta.web.

   Field Partner  "Up next" (Cards): the next task with when, place, apartment and its contact, and a Start button (PATCH partnertask/{id}/status,
                  hidden once In Progress or Completed). Replaces the old "Next Task" section (hidden, not deleted).
   Apartment      "Earnings" (this month, last month, upcoming; the bookings' own amounts, no payout maths) and "Next 14 days" (Cards, one row per day:
                  Free / Booked / Pending badge) from GET konnet/home/apartment-partner/calendar?days=14&date={{Today}}. Change 14 to 7 here, nothing else.
   Brand          "Next booking" (Cards): the soonest live booking with the Cancel button the Bookings list already uses.
   Admin          "Bookings this week" (confirmed, pending, confirmed value, next 7 days) and "No task today" (approved partners with nothing scheduled).
   Navigate and Call on Up next are link row actions (https / tel only) and the calendar is the day strip (layout 11): both need dowhatta.web PR 116
   (generic, in the runtime). Until it is deployed the buttons are not drawn and the strip falls back to a plain card.
   Field types (PageFieldType): 2 Label, 41 Currency. Layout: 8 Cards, 11 Strip. */
SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;

DECLARE @ProductId int = (SELECT Id FROM dbo.Product WHERE Code = 'KONNET' AND IsDeleted = 0);
IF @ProductId IS NULL THROW 50001, 'No live product with code KONNET', 1;
DECLARE @Now datetimeoffset = SYSDATETIMEOFFSET();
DECLARE @pages TABLE (Slug nvarchar(256), Id int);
INSERT @pages SELECT p.Slug, p.Id FROM dbo.FeaturePage p JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId
 WHERE f.ProductId = @ProductId AND f.IsDeleted = 0 AND p.IsDeleted = 0 AND p.Slug IN ('admin/dashboard', 'home/field-partner', 'home/apartment-partner', 'brand/dashboard');
IF (SELECT COUNT(*) FROM @pages) <> 4 THROW 50003, 'One of the four home pages is missing; nothing changed', 1;
DECLARE @Admin int = (SELECT Id FROM @pages WHERE Slug = 'admin/dashboard'), @Fp int = (SELECT Id FROM @pages WHERE Slug = 'home/field-partner'),
        @Apt int = (SELECT Id FROM @pages WHERE Slug = 'home/apartment-partner'), @Brand int = (SELECT Id FROM @pages WHERE Slug = 'brand/dashboard');
IF NOT EXISTS (SELECT 1 FROM dbo.PageSection WHERE FeaturePageId = @Apt AND PageTitle = N'Booking requests' AND IsDeleted = 0)
  THROW 50004, 'Run konnet-home-first-group.sql first', 1;

DECLARE @AdminUrl nvarchar(100) = N'/api/product/konnet/home/admin', @FpUrl nvarchar(100) = N'/api/product/konnet/home/field-partner',
        @AptUrl nvarchar(100) = N'/api/product/konnet/home/apartment-partner', @BrandUrl nvarchar(100) = N'/api/product/konnet/home/brand-partner';
DECLARE @DayStatus nvarchar(max) = N'[{"Text":"Booked","Value":"booked","Style":"success"},{"Text":"Pending","Value":"pending","Style":"warning"},{"Text":"Free","Value":"free","Style":"info"}]';
DECLARE @BookingStatus nvarchar(max) = N'[{"Text":"Confirmed","Value":"Confirmed","Style":"success"},{"Text":"Pending","Value":"Pending","Style":"warning"},{"Text":"Cancelled","Value":"Cancelled","Style":"danger"}]';
DECLARE @Start nvarchar(max) = N'[{"key":"start","label":"Start","style":"success","httpMethod":"PATCH","url":"/api/product/partnertask/{{Row.id}}/status","body":{"status":"In Progress"},"hideWhen":{"status":["In Progress","Check-in","Completed"]}},'
  + N'{"key":"navigate","label":"Navigate","href":"https://www.google.com/maps/dir/?api=1&destination={{Row.latitude}},{{Row.longitude}}"},'
  + N'{"key":"call","label":"Call","href":"tel:{{Row.contactNumber}}"}]';
DECLARE @Cancel nvarchar(max) = N'[{"key":"cancel","label":"Cancel booking","style":"danger","httpMethod":"POST","url":"/api/product/booking/{{Row.id}}/cancel","confirm":"Cancel this booking?","hideWhen":{"canCancel":"false"}}]';

BEGIN TRAN;

DECLARE @new TABLE (PageId int, Title nvarchar(100), Entity nvarchar(100), Ord int, Layout int NULL, Flow nvarchar(max));
INSERT @new VALUES
 (@Fp, N'Up next', N'PartnerTask', -97, 8,
   N'{"events":{"OnLoad":[{"action":"callApi","url":"' + @FpUrl + N'","httpMethod":"GET","resultPath":"nextUp","bindAs":"list"}],"OnRowClick":[{"action":"navigate","route":"tasks/{{Row.id}}"}]},"rowActions":' + @Start + N',"list":{"refresh":false,"emptyText":"No task coming up"},"section":{"cssClass":"konnet-admin"}}'),
 (@Apt, N'Earnings', N'Booking', -97, NULL,
   N'{"events":{"OnLoad":[{"action":"callApi","url":"' + @AptUrl + N'","httpMethod":"GET","resultPath":"earnings","bindAs":"object"}]},"section":{"cssClass":"konnet-admin"}}'),
 (@Apt, N'Next 14 days', N'Booking', -96, 11,
   N'{"events":{"OnLoad":[{"action":"callApi","url":"' + @AptUrl + N'/calendar?days=14&date={{Today}}","httpMethod":"GET","bindAs":"list"}]},"list":{"refresh":false,"search":false,"emptyText":"No days to show"},"section":{"cssClass":"konnet-admin"}}'),
 (@Brand, N'Next booking', N'Booking', -97, 8,
   N'{"events":{"OnLoad":[{"action":"callApi","url":"' + @BrandUrl + N'","httpMethod":"GET","resultPath":"nextBooking","bindAs":"list"}]},"rowActions":' + @Cancel + N',"list":{"refresh":false,"emptyText":"No upcoming booking"},"section":{"cssClass":"konnet-admin"}}'),
 (@Admin, N'Bookings this week', N'Booking', -98, NULL,
   N'{"events":{"OnLoad":[{"action":"callApi","url":"' + @AdminUrl + N'","httpMethod":"GET","resultPath":"bookings","bindAs":"object"}]},"section":{"cssClass":"konnet-admin"}}'),
 (@Admin, N'No task today', N'PartnerTask', -97, 8,
   N'{"events":{"OnLoad":[{"action":"callApi","url":"' + @AdminUrl + N'","httpMethod":"GET","resultPath":"idlePartners","bindAs":"list"}]},"list":{"refresh":false,"emptyText":"Every approved partner has a task today"},"section":{"cssClass":"konnet-admin"}}');
INSERT dbo.PageSection (FeaturePageId, PageTitle, EntityName, DisplayOrder, IsVisible, LayoutTemplate, WorkflowJson, IsPublic, IsActive, CreatedAt, IsDeleted)
SELECT n.PageId, n.Title, n.Entity, n.Ord, 1, n.Layout, n.Flow, 0, 1, @Now, 0 FROM @new n
WHERE NOT EXISTS (SELECT 1 FROM dbo.PageSection x WHERE x.FeaturePageId = n.PageId AND x.PageTitle = n.Title AND x.IsDeleted = 0);

DECLARE @s TABLE (PageId int, Title nvarchar(100), Id int);
INSERT @s SELECT n.PageId, n.Title, (SELECT TOP 1 x.Id FROM dbo.PageSection x WHERE x.FeaturePageId = n.PageId AND x.PageTitle = n.Title AND x.IsDeleted = 0 ORDER BY x.Id) FROM @new n;

/* Fields: (page, section, entity field, label, type, options, order). Rows draw in this order; Cards put the first field as the title. */
DECLARE @f TABLE (PageId int, Title nvarchar(100), E nvarchar(100), Label nvarchar(100), Type int, Opt nvarchar(max) NULL, N int, Width int);
INSERT @f VALUES
 (@Fp, N'Up next', N'when', N'When', 2, NULL, 1, 12), (@Fp, N'Up next', N'title', N'Task', 2, NULL, 2, 12), (@Fp, N'Up next', N'place', N'Place', 2, NULL, 3, 12),
 (@Fp, N'Up next', N'apartmentName', N'Apartment', 2, NULL, 4, 6), (@Fp, N'Up next', N'contactPerson', N'Contact', 2, NULL, 5, 6),
 (@Fp, N'Up next', N'contactNumber', N'Phone', 2, NULL, 6, 6), (@Fp, N'Up next', N'status', N'Status', 2, NULL, 7, 6),
 (@Apt, N'Earnings', N'ThisMonth', N'This month', 41, NULL, 1, 6), (@Apt, N'Earnings', N'LastMonth', N'Last month', 41, NULL, 2, 6), (@Apt, N'Earnings', N'Upcoming', N'Upcoming', 41, NULL, 3, 12),
 (@Apt, N'Next 14 days', N'day', N'Day', 2, NULL, 1, 12), (@Apt, N'Next 14 days', N'status', N'Status', 2, @DayStatus, 2, 6), (@Apt, N'Next 14 days', N'label', N'Bookings', 2, NULL, 3, 6),
 (@Admin, N'Bookings this week', N'Confirmed', N'Confirmed', 2, NULL, 1, 6), (@Admin, N'Bookings this week', N'Pending', N'Pending', 2, NULL, 2, 6), (@Admin, N'Bookings this week', N'Value', N'Confirmed value', 41, NULL, 3, 12),
 (@Admin, N'No task today', N'fullName', N'Partner', 2, NULL, 1, 6), (@Admin, N'No task today', N'city', N'City', 2, NULL, 2, 6);
INSERT dbo.PageField (PageSectionId, FieldName, FieldType, EntityFieldName, OptionsJson, DisplayOrder, IsRequired, IsVisible, IsReadOnly, Row, Width, IsActive, IsDeleted, CreatedAt)
SELECT s.Id, f.Label, f.Type, f.E, f.Opt, f.N, 0, 1, 1, f.N, f.Width, 1, 0, @Now
FROM @f f JOIN @s s ON s.PageId = f.PageId AND s.Title = f.Title
WHERE s.Id IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.PageField x WHERE x.PageSectionId = s.Id AND x.EntityFieldName = f.E AND x.IsDeleted = 0);

/* Brand "Next booking": the fields of "My bookings" (same API row shape), copied so dates, amounts and badges are drawn exactly as there ("31 Dec 2026", not the raw value). */
DECLARE @BrandNext int = (SELECT Id FROM @s WHERE PageId = @Brand AND Title = N'Next booking'),
        @BrandBookings int = (SELECT TOP 1 Id FROM dbo.PageSection WHERE FeaturePageId = @Brand AND PageTitle = N'My bookings' AND IsDeleted = 0 ORDER BY Id);
IF @BrandBookings IS NULL THROW 50005, 'Section "My bookings" of brand/dashboard is missing; nothing changed', 1;
INSERT dbo.PageField (PageSectionId, FieldName, FieldType, EntityFieldName, Value, Placeholder, Tooltip, OptionsJson, DisplayOrder, IsRequired, IsVisible, IsReadOnly, Row, Width, IsActive, IsDeleted, CreatedAt)
SELECT @BrandNext, f.FieldName, f.FieldType, f.EntityFieldName, f.Value, f.Placeholder, f.Tooltip, f.OptionsJson, f.DisplayOrder, 0, f.IsVisible, 1, f.Row, f.Width, 1, 0, @Now
FROM dbo.PageField f WHERE f.PageSectionId = @BrandBookings AND f.IsDeleted = 0
  AND NOT EXISTS (SELECT 1 FROM dbo.PageField x WHERE x.PageSectionId = @BrandNext AND x.EntityFieldName = f.EntityFieldName AND x.IsDeleted = 0);

/* The old Next Task section gives way to "Up next" (hidden, kept for the undo). */
UPDATE dbo.PageSection SET IsVisible = 0, ModifiedAt = @Now WHERE FeaturePageId = @Fp AND PageTitle IN (N'Next Task', N'Next task') AND IsDeleted = 0 AND IsVisible = 1;

/* Order (negative orders sit above the page's older sections; see group 1). */
UPDATE s SET s.DisplayOrder = n.Ord, s.ModifiedAt = @Now FROM dbo.PageSection s JOIN @new n ON n.PageId = s.FeaturePageId AND n.Title = s.PageTitle
WHERE s.IsDeleted = 0 AND s.DisplayOrder <> n.Ord;

/* Rows with a Start or Cancel button draw it only for a role that can edit the page. */
UPDATE a SET a.CanEdit = 1 FROM dbo.ProductRoleAccess a JOIN dbo.ProductRole r ON r.Id = a.ProductRoleId
WHERE r.ProductId = @ProductId AND a.CanEdit = 0 AND ((r.RoleKey = 'FieldPartner' AND a.FeaturePageId = @Fp) OR (r.RoleKey = 'BrandPartner' AND a.FeaturePageId = @Brand));
INSERT dbo.ProductRoleAccess (ProductRoleId, ProductFeatureId, FeaturePageId, CanEdit, CreatedAt)
SELECT r.Id, p.ProductFeatureId, p.Id, 1, @Now FROM dbo.ProductRole r JOIN dbo.FeaturePage p ON p.Id IN (@Fp, @Brand)
WHERE r.ProductId = @ProductId AND r.IsDeleted = 0 AND ((r.RoleKey = 'FieldPartner' AND p.Id = @Fp) OR (r.RoleKey = 'BrandPartner' AND p.Id = @Brand))
  AND NOT EXISTS (SELECT 1 FROM dbo.ProductRoleAccess x WHERE x.ProductRoleId = r.Id AND x.FeaturePageId = p.Id);

COMMIT;

SELECT p.Slug, s.DisplayOrder, s.PageTitle, s.LayoutTemplate, s.IsVisible, (SELECT COUNT(*) FROM dbo.PageField f WHERE f.PageSectionId = s.Id AND f.IsDeleted = 0) AS Fields
FROM dbo.PageSection s JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId
WHERE s.FeaturePageId IN (@Admin, @Fp, @Apt, @Brand) AND s.IsDeleted = 0 ORDER BY p.Slug, s.DisplayOrder, s.Id;

/* Undo (run by hand, then publish): removes the six new sections with their fields and shows the old Next Task again. CanEdit stays 1 (harmless).
BEGIN TRAN;
UPDATE f SET f.IsDeleted = 1, f.ModifiedAt = SYSDATETIMEOFFSET() FROM dbo.PageField f JOIN dbo.PageSection s ON s.Id = f.PageSectionId JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId
WHERE s.IsDeleted = 0 AND ((p.Slug = 'home/field-partner' AND s.PageTitle = 'Up next') OR (p.Slug = 'home/apartment-partner' AND s.PageTitle IN ('Earnings', 'Next 14 days'))
   OR (p.Slug = 'brand/dashboard' AND s.PageTitle = 'Next booking') OR (p.Slug = 'admin/dashboard' AND s.PageTitle IN ('Bookings this week', 'No task today')));
UPDATE s SET s.IsDeleted = 1, s.ModifiedAt = SYSDATETIMEOFFSET() FROM dbo.PageSection s JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId
WHERE s.IsDeleted = 0 AND ((p.Slug = 'home/field-partner' AND s.PageTitle = 'Up next') OR (p.Slug = 'home/apartment-partner' AND s.PageTitle IN ('Earnings', 'Next 14 days'))
   OR (p.Slug = 'brand/dashboard' AND s.PageTitle = 'Next booking') OR (p.Slug = 'admin/dashboard' AND s.PageTitle IN ('Bookings this week', 'No task today')));
UPDATE s SET s.IsVisible = 1, s.ModifiedAt = SYSDATETIMEOFFSET() FROM dbo.PageSection s JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId
WHERE p.Slug = 'home/field-partner' AND s.PageTitle IN ('Next Task', 'Next task') AND s.IsDeleted = 0;
COMMIT; */

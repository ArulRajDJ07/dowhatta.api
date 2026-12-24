/* Konnet draft metadata (PlatformDB): the Apartment Partner, Field Partner home and Admin lists as the deck's cards.
   Uses only section types and list options that already exist (Cards 8, Tiles 7, status badges from OptionsJson
   "Style"). Data only, nothing published, idempotent, one transaction. Sections are found by page slug and title.
   - Apartment Partner home: My apartments and Upcoming bookings as cards (the event as the title, date, time,
     brand and amount under it, the status as a badge), Quick actions as tiles.
   - Apartment Partner bookings (availability/bookings): the same booking cards, with the event, brand and
     apartment names the API already returns.
   - Apartments (apartments), Field Partner home lists, Admin approvals and Approve Partners: cards. */
SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;

DECLARE @ProductId int = (SELECT Id FROM dbo.Product WHERE Code = 'KONNET' AND IsDeleted = 0);
IF @ProductId IS NULL THROW 50001, 'No live product with code KONNET', 1;
DECLARE @Now datetimeoffset = SYSDATETIMEOFFSET();
DECLARE @BookingStatus nvarchar(max) = N'[{"Text":"Confirmed","Value":"Confirmed","Style":"success"},{"Text":"Pending","Value":"Pending","Style":"warning"},{"Text":"Cancelled","Value":"Cancelled","Style":"danger"}]';

DECLARE @s TABLE (Slug nvarchar(256), Title nvarchar(256), Template int, Id int);
INSERT @s (Slug, Title, Template, Id)
SELECT v.Slug, v.Title, v.Template,
       (SELECT TOP 1 s.Id FROM dbo.PageSection s JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId
        WHERE f.ProductId = @ProductId AND p.Slug = v.Slug AND s.PageTitle = v.Title AND s.IsDeleted = 0 AND p.IsDeleted = 0 ORDER BY s.Id)
FROM (VALUES ('home/apartment-partner','My apartments',8), ('home/apartment-partner','Upcoming bookings',8), ('home/apartment-partner','Quick actions',7),
             ('availability/bookings','Bookings',8), ('apartments','Apartments',8),
             ('home/field-partner','Later tasks',8), ('home/field-partner','My apartments',8),
             ('admin/approvals','Pending approvals',8), ('admin/dashboard','Approve Partners',8)) v(Slug, Title, Template);
IF EXISTS (SELECT 1 FROM @s WHERE Id IS NULL) THROW 50002, 'A section to restyle is missing', 1;
DECLARE @HomeBookings int = (SELECT Id FROM @s WHERE Slug = 'home/apartment-partner' AND Title = 'Upcoming bookings'),
        @Bookings int = (SELECT Id FROM @s WHERE Slug = 'availability/bookings');

BEGIN TRAN;

UPDATE ps SET ps.LayoutTemplate = s.Template, ps.ModifiedAt = @Now
FROM dbo.PageSection ps JOIN @s s ON s.Id = ps.Id WHERE ISNULL(ps.LayoutTemplate, 0) <> s.Template;

/* The bookings page: add the names the API returns. */
DECLARE @b TABLE (EntityFieldName nvarchar(256), FieldName nvarchar(256));
INSERT @b VALUES ('EventName','Event'), ('BrandName','Brand'), ('ApartmentName','Apartment');
INSERT dbo.PageField (PageSectionId, FieldName, FieldType, EntityFieldName, DisplayOrder, IsRequired, IsVisible, IsReadOnly, Row, Width, IsActive, IsDeleted, CreatedAt)
SELECT @Bookings, b.FieldName, 2, b.EntityFieldName, 9, 0, 1, 1, 1, 6, 1, 0, @Now FROM @b b
WHERE NOT EXISTS (SELECT 1 FROM dbo.PageField x WHERE x.PageSectionId = @Bookings AND x.EntityFieldName = b.EntityFieldName AND x.IsDeleted = 0);

/* Both booking lists: the event first, then date, time, brand, apartment, amount; the status as a badge. */
UPDATE fd SET fd.DisplayOrder = o.N, fd.Row = o.N, fd.ModifiedAt = @Now
FROM dbo.PageField fd JOIN (VALUES ('EventName',1), ('BookingDate',2), ('TimeSlot',3), ('BrandName',4), ('ApartmentName',5), ('Amount',6), ('Status',7)) o(E, N) ON o.E = fd.EntityFieldName
WHERE fd.PageSectionId IN (@HomeBookings, @Bookings) AND fd.IsDeleted = 0 AND (fd.DisplayOrder <> o.N OR ISNULL(fd.Row, 0) <> o.N);
UPDATE dbo.PageField SET OptionsJson = @BookingStatus, ModifiedAt = @Now
WHERE PageSectionId IN (@HomeBookings, @Bookings) AND EntityFieldName = 'Status' AND IsDeleted = 0 AND ISNULL(OptionsJson, N'') NOT LIKE N'%"Style"%';

/* Admin approvals: the status as a badge. */
UPDATE fd SET fd.OptionsJson = N'[{"Text":"Approved","Value":"Approved","Style":"success"},{"Text":"Pending","Value":"Pending","Style":"warning"},{"Text":"Rejected","Value":"Rejected","Style":"danger"}]', fd.ModifiedAt = @Now
FROM dbo.PageField fd JOIN @s s ON s.Id = fd.PageSectionId
WHERE s.Slug = 'admin/approvals' AND fd.EntityFieldName = 'Status' AND fd.IsDeleted = 0 AND ISNULL(fd.OptionsJson, N'') NOT LIKE N'%"Style"%';

/* Home lists: no Refresh button, as on the deck. */
UPDATE ps SET ps.WorkflowJson = CASE WHEN JSON_QUERY(ps.WorkflowJson, '$.list') IS NULL
                                    THEN JSON_MODIFY(ps.WorkflowJson, '$.list', JSON_QUERY(N'{"refresh":false}'))
                                    ELSE JSON_MODIFY(ps.WorkflowJson, '$.list.refresh', CAST(0 AS bit)) END, ps.ModifiedAt = @Now
FROM dbo.PageSection ps JOIN @s s ON s.Id = ps.Id
WHERE s.Slug LIKE 'home/%' AND ISJSON(ps.WorkflowJson) = 1 AND JSON_VALUE(ps.WorkflowJson, '$.list.refresh') IS NULL;

COMMIT;

SELECT s.Slug, s.Title, ps.LayoutTemplate FROM @s s JOIN dbo.PageSection ps ON ps.Id = s.Id;

/* Undo (run by hand, Konnet only). It assumes these sections had no layout template, no list.refresh and no status badges
   before this script, which is what the script's own checks look for; adjust if a section was set up otherwise. Field order
   (DisplayOrder, Row) is not restored. The three name fields on availability/bookings are removed; if that page already
   had any of them before this script, restore those by hand.
BEGIN TRAN;
DECLARE @Ids TABLE (Id int, Slug nvarchar(256));
INSERT @Ids (Id, Slug)
SELECT s.Id, p.Slug FROM dbo.PageSection s JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId JOIN dbo.Product pr ON pr.Id = f.ProductId
WHERE pr.Code = 'KONNET' AND s.IsDeleted = 0 AND p.IsDeleted = 0
  AND ((p.Slug = 'home/apartment-partner' AND s.PageTitle IN ('My apartments', 'Upcoming bookings', 'Quick actions'))
    OR (p.Slug = 'availability/bookings' AND s.PageTitle = 'Bookings') OR (p.Slug = 'apartments' AND s.PageTitle = 'Apartments')
    OR (p.Slug = 'home/field-partner' AND s.PageTitle IN ('Later tasks', 'My apartments'))
    OR (p.Slug = 'admin/approvals' AND s.PageTitle = 'Pending approvals') OR (p.Slug = 'admin/dashboard' AND s.PageTitle = 'Approve Partners'));
UPDATE dbo.PageSection SET LayoutTemplate = NULL, ModifiedAt = SYSDATETIMEOFFSET() WHERE Id IN (SELECT Id FROM @Ids);
UPDATE ps SET WorkflowJson = JSON_MODIFY(ps.WorkflowJson, '$.list.refresh', NULL), ModifiedAt = SYSDATETIMEOFFSET()
FROM dbo.PageSection ps JOIN @Ids i ON i.Id = ps.Id WHERE i.Slug LIKE 'home/%' AND ISJSON(ps.WorkflowJson) = 1 AND JSON_VALUE(ps.WorkflowJson, '$.list.refresh') = 'false';
UPDATE fd SET OptionsJson = NULL, ModifiedAt = SYSDATETIMEOFFSET() FROM dbo.PageField fd JOIN @Ids i ON i.Id = fd.PageSectionId
WHERE fd.EntityFieldName = 'Status' AND fd.IsDeleted = 0 AND fd.OptionsJson LIKE N'%"Style"%'
  AND (i.Slug = 'admin/approvals' OR i.Slug = 'availability/bookings' OR i.Id IN (SELECT Id FROM @Ids WHERE Slug = 'home/apartment-partner'));
UPDATE fd SET IsDeleted = 1, ModifiedAt = SYSDATETIMEOFFSET() FROM dbo.PageField fd JOIN @Ids i ON i.Id = fd.PageSectionId
WHERE i.Slug = 'availability/bookings' AND fd.IsDeleted = 0 AND fd.EntityFieldName IN ('EventName', 'BrandName', 'ApartmentName');
COMMIT;
*/

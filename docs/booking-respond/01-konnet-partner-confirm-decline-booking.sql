/* Konnet draft metadata (PlatformDB): Confirm and Decline buttons for a booking request.
   Data only, no schema change, nothing published. Idempotent, one transaction. NOT run by Claude on any database:
   review it, run it on dev (after 1 January), then republish Konnet.

   Needs the API change that adds POST api/product/booking/{id}/confirm and /decline and the "canConfirm" / "canDecline"
   fields on GET booking/mine, GET konnet/bookings/admin and GET konnet/bookings/{id}. Without it the buttons never show
   (a row without the field is not hidden, so run this AFTER the API is deployed).

   Who: the apartment's own partner (Apartment Partner role, contact number) and Admin. The server checks this; the buttons
   are hidden for everyone else's rows and for requests that are not Pending (Confirm also for a date that has passed).
   Decline sets the booking to Cancelled with no charge, so the brand sees "Cancelled" and the slot is free again.

   1. Apartment Partner "Bookings" list (page availability/bookings): Confirm and Decline on each row.
   2. Admin "All bookings" list (page admin/bookings, section "Bookings"): the same.
   3. Booking details page (availability/bookings/{id}): a small "Your answer" card with the status and the same two buttons.
   4. The buttons only draw for a role that can edit the page, so Apartment Partner gets edit on availability/bookings and
      availability/bookings/{id}, and Admin on admin/bookings (only where a page-level access row says 0 today; a role with
      no page-level row gets one). If access for these pages comes from a feature-wide row, the select at the end shows it:
      change that by hand, it is wider than these pages.
   Each section's existing WorkflowJson (OnLoad, tabs, row tap) is kept; only "rowActions" is added or replaced.
   Field types (PageFieldType): 2 Label. Section layoutTemplate: 8 Cards. */
SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;

DECLARE @ProductId int = (SELECT Id FROM dbo.Product WHERE Code = 'KONNET' AND IsDeleted = 0);
IF @ProductId IS NULL THROW 50001, 'No live product with code KONNET', 1;
DECLARE @Now datetimeoffset = SYSDATETIMEOFFSET();
DECLARE @AdminRole int = (SELECT Id FROM dbo.ProductRole WHERE ProductId = @ProductId AND RoleKey = 'Admin' AND IsDeleted = 0);
DECLARE @ApartmentRole int = (SELECT Id FROM dbo.ProductRole WHERE ProductId = @ProductId AND RoleKey = 'ApartmentPartner' AND IsDeleted = 0);
IF @AdminRole IS NULL OR @ApartmentRole IS NULL THROW 50002, 'Role Admin or ApartmentPartner not found', 1;

DECLARE @ListPage int = (SELECT TOP 1 p.Id FROM dbo.FeaturePage p JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId
                         WHERE f.ProductId = @ProductId AND f.IsDeleted = 0 AND p.IsDeleted = 0 AND p.Slug = 'availability/bookings');
DECLARE @DetailPage int = (SELECT TOP 1 p.Id FROM dbo.FeaturePage p JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId
                           WHERE f.ProductId = @ProductId AND f.IsDeleted = 0 AND p.IsDeleted = 0 AND p.Slug = 'availability/bookings/{id}');
DECLARE @AdminPage int = (SELECT TOP 1 p.Id FROM dbo.FeaturePage p JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId
                          WHERE f.ProductId = @ProductId AND f.IsDeleted = 0 AND p.IsDeleted = 0 AND p.Slug = 'admin/bookings');
IF @ListPage IS NULL OR @DetailPage IS NULL OR @AdminPage IS NULL
    THROW 50003, 'Pages availability/bookings, availability/bookings/{id} or admin/bookings not found (run konnet-booking-views.sql first)', 1;

DECLARE @Actions nvarchar(max) = N'['
  + N'{"key":"confirm","label":"Confirm","style":"success","httpMethod":"POST","url":"/api/product/booking/{{Row.id}}/confirm","confirm":"Confirm this booking?","hideWhen":{"canConfirm":"false"}},'
  + N'{"key":"decline","label":"Decline","style":"danger","httpMethod":"POST","url":"/api/product/booking/{{Row.id}}/decline","confirm":"Decline this booking? The brand will see it as cancelled.","hideWhen":{"canDecline":"false"}}]';

BEGIN TRAN;

/* ---------- 1 and 2. The two lists ---------- */
UPDATE dbo.PageSection
SET WorkflowJson = JSON_MODIFY(WorkflowJson, '$.rowActions', JSON_QUERY(@Actions)), ModifiedAt = @Now
WHERE FeaturePageId IN (@ListPage, @AdminPage) AND PageTitle = 'Bookings' AND IsDeleted = 0
  AND ISJSON(WorkflowJson) = 1 AND WorkflowJson NOT LIKE N'%booking/{{Row.id}}/confirm%';
IF (SELECT COUNT(*) FROM dbo.PageSection WHERE FeaturePageId IN (@ListPage, @AdminPage) AND PageTitle = 'Bookings' AND IsDeleted = 0
      AND WorkflowJson LIKE N'%booking/{{Row.id}}/confirm%') <> 2
    THROW 50004, 'Expected the "Bookings" sections of both lists to have a valid WorkflowJson; nothing changed', 1;

/* ---------- 3. The details page gets a small card with the answer buttons ---------- */
IF NOT EXISTS (SELECT 1 FROM dbo.PageSection WHERE FeaturePageId = @DetailPage AND PageTitle = 'Your answer' AND IsDeleted = 0)
    INSERT dbo.PageSection (FeaturePageId, PageTitle, Description, EntityName, DisplayOrder, LayoutTemplate, IsVisible, IsPublic, IsActive, IsDeleted, CreatedAt, WorkflowJson)
    VALUES (@DetailPage, 'Your answer', 'Confirm or decline this request. Only shown while it is waiting for an answer.', 'Booking', 3, 8, 1, 0, 1, 0, @Now,
            N'{"events":{"OnLoad":[{"action":"callApi","url":"/api/product/konnet/bookings/{{Route.id}}?date={{Today}}","httpMethod":"GET","bindAs":"object"}]},"rowActions":' + @Actions + N'}');
DECLARE @AnswerSection int = (SELECT TOP 1 Id FROM dbo.PageSection WHERE FeaturePageId = @DetailPage AND PageTitle = 'Your answer' AND IsDeleted = 0 ORDER BY Id);
IF NOT EXISTS (SELECT 1 FROM dbo.PageField WHERE PageSectionId = @AnswerSection AND EntityFieldName = 'Status' AND IsDeleted = 0)
    INSERT dbo.PageField (PageSectionId, FieldName, FieldType, EntityFieldName, OptionsJson, DisplayOrder, IsRequired, IsVisible, IsReadOnly, Row, Width, IsActive, IsDeleted, CreatedAt)
    VALUES (@AnswerSection, 'Status', 2, 'Status', N'[{"Text":"Confirmed","Value":"Confirmed","Style":"success"},{"Text":"Pending","Value":"Pending","Style":"warning"},{"Text":"Cancelled","Value":"Cancelled","Style":"danger"}]',
            1, 0, 1, 1, 1, 12, 1, 0, @Now);

/* ---------- 4. Edit right (buttons draw only for a role that can edit the page) ---------- */
UPDATE a SET a.CanEdit = 1
FROM dbo.ProductRoleAccess a
JOIN (VALUES (@ApartmentRole, @ListPage), (@ApartmentRole, @DetailPage), (@AdminRole, @AdminPage)) k(RoleId, PageId)
  ON a.ProductRoleId = k.RoleId AND a.FeaturePageId = k.PageId
WHERE a.CanEdit = 0;
INSERT dbo.ProductRoleAccess (ProductRoleId, ProductFeatureId, FeaturePageId, CanEdit, CreatedAt)
SELECT k.RoleId, p.ProductFeatureId, p.Id, 1, @Now
FROM (VALUES (@ApartmentRole, @ListPage), (@ApartmentRole, @DetailPage), (@AdminRole, @AdminPage)) k(RoleId, PageId)
JOIN dbo.FeaturePage p ON p.Id = k.PageId
WHERE NOT EXISTS (SELECT 1 FROM dbo.ProductRoleAccess x WHERE x.ProductRoleId = k.RoleId AND x.FeaturePageId = k.PageId);

COMMIT;

SELECT s.Id, p.Slug, s.PageTitle, CASE WHEN s.WorkflowJson LIKE N'%/confirm%' THEN 'has Confirm/Decline' ELSE 'none' END AS Buttons
FROM dbo.PageSection s JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId
WHERE p.Id IN (@ListPage, @DetailPage, @AdminPage) AND s.IsDeleted = 0 ORDER BY p.Slug, s.DisplayOrder;
SELECT r.RoleKey, p.Slug, a.FeaturePageId, a.CanEdit FROM dbo.ProductRoleAccess a JOIN dbo.ProductRole r ON r.Id = a.ProductRoleId
LEFT JOIN dbo.FeaturePage p ON p.Id = a.FeaturePageId
WHERE r.Id IN (@AdminRole, @ApartmentRole) AND (a.FeaturePageId IN (@ListPage, @DetailPage, @AdminPage)
   OR (a.FeaturePageId IS NULL AND a.ProductFeatureId IN (SELECT ProductFeatureId FROM dbo.FeaturePage WHERE Id IN (@ListPage, @DetailPage, @AdminPage))));

/* ---------- Undo (run by hand) ----------
BEGIN TRAN;
UPDATE s SET s.WorkflowJson = JSON_MODIFY(s.WorkflowJson, '$.rowActions', NULL), s.ModifiedAt = SYSDATETIMEOFFSET()
FROM dbo.PageSection s JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId JOIN dbo.Product pr ON pr.Id = f.ProductId
WHERE pr.Code = 'KONNET' AND p.Slug IN ('availability/bookings', 'admin/bookings') AND s.PageTitle = 'Bookings' AND s.IsDeleted = 0
  AND JSON_VALUE(s.WorkflowJson, '$.rowActions[0].key') = 'confirm' AND JSON_VALUE(s.WorkflowJson, '$.rowActions[1].key') = 'decline'
  AND JSON_VALUE(s.WorkflowJson, '$.rowActions[2].key') IS NULL;
UPDATE f SET f.IsDeleted = 1 FROM dbo.PageField f JOIN dbo.PageSection s ON s.Id = f.PageSectionId JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId
WHERE p.Slug = 'availability/bookings/{id}' AND s.PageTitle = 'Your answer' AND s.IsDeleted = 0;
UPDATE s SET s.IsDeleted = 1 FROM dbo.PageSection s JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId
WHERE p.Slug = 'availability/bookings/{id}' AND s.PageTitle = 'Your answer' AND s.IsDeleted = 0;
-- Edit right: if these pages had CanEdit = 0 before step 4 (check the "before" select you ran first), put it back:
-- UPDATE a SET a.CanEdit = 0 FROM dbo.ProductRoleAccess a JOIN dbo.FeaturePage p ON p.Id = a.FeaturePageId JOIN dbo.ProductRole r ON r.Id = a.ProductRoleId
-- WHERE (r.RoleKey = 'ApartmentPartner' AND p.Slug IN ('availability/bookings', 'availability/bookings/{id}')) OR (r.RoleKey = 'Admin' AND p.Slug = 'admin/bookings');
COMMIT; */

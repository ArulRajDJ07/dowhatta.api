/* Konnet draft metadata (PlatformDB): form fixes from the 26 Dec 2026 full test. Data only, no schema change, draft
   rows only: nothing is published (publish Konnet afterwards). Idempotent: a second run changes nothing. One
   transaction; it aborts with no change if KONNET or a page below is missing. NOT run on dev (paused until 1 Jan).
   Undo: 02-konnet-form-fixes-revert.sql. Look first at 00-konnet-form-fixes-precheck.select.sql.

   1. #12, #25  No negative numbers: the field's validationRulesJson gets "min":0 where it has no "min" yet, on
        Add Apartment: Total households, Booking charges, Booking window (days), Max visitors
        Book (promote/book): Total amount;   Create Post (promote/post): Budget from, Budget to.
      The web checks "min" before saving and shows "Enter 0 or more.".
   2. #12       PIN code: pattern ^\d{6}$ on every Pincode field that has no pattern (same as konnet-live-check-fixes.sql,
      repeated here so this folder is complete; a field that already has a pattern is left alone).
   3. #15       Add Task goes to the Admin's task list (admin/tasks) after saving, not to My Tasks (tasks), which
      loads the signed-in field partner's own tasks and refuses an Admin.
   4. #19       Add Apartment leaves the form after saving: it goes to My Apartments (apartments). Only when the page
      has no OnSave steps and no routeRules yet.
   5. #16       The task time in the Admin's task lists is a Time field (shown 3:00 PM), not a text box (15:00:00).
      Pages: admin/tasks "Tasks"; field-partners/{id} "Today's tasks" and "All tasks".
   #13 (households not saved) is konnet-add-apartment-payload.sql: its payloadMap lacks TotalHouseholds. Run that one. */
SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;

DECLARE @ProductId int = (SELECT Id FROM dbo.Product WHERE Code = 'KONNET' AND IsDeleted = 0);
IF @ProductId IS NULL THROW 50001, 'No live product with code KONNET', 1;
DECLARE @Now datetimeoffset = SYSDATETIMEOFFSET();

/* Pages that must exist. */
DECLARE @need TABLE (Slug nvarchar(256));
INSERT @need VALUES ('apartments/add'), ('apartments'), ('tasks/add'), ('admin/tasks'), ('promote/book'), ('promote/post');
IF EXISTS (SELECT 1 FROM @need n WHERE NOT EXISTS (
    SELECT 1 FROM dbo.FeaturePage p JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId
    WHERE f.ProductId = @ProductId AND f.IsDeleted = 0 AND p.IsDeleted = 0 AND p.Slug = n.Slug))
    THROW 50002, 'A page is missing (apartments/add, apartments, tasks/add, admin/tasks, promote/book or promote/post)', 1;

BEGIN TRAN;

/* ---------- 1. min 0 ---------- */
DECLARE @nonneg TABLE (Slug nvarchar(256), EntityFieldName nvarchar(256));
INSERT @nonneg VALUES ('apartments/add','TotalHouseholds'), ('apartments/add','BookingCharges'), ('apartments/add','BookingWindowDays'),
                      ('apartments/add','MaxVisitorsAllowed'), ('promote/book','Amount'), ('promote/post','BudgetMin'), ('promote/post','BudgetMax');
UPDATE fd SET fd.ModifiedAt = @Now,
    fd.ValidationRulesJson = CASE WHEN NULLIF(LTRIM(fd.ValidationRulesJson), N'') IS NULL THEN N'{"min":0}'
                                  ELSE JSON_MODIFY(fd.ValidationRulesJson, '$.min', 0) END
FROM dbo.PageField fd
JOIN dbo.PageSection s ON s.Id = fd.PageSectionId AND s.IsDeleted = 0
JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId AND p.IsDeleted = 0
JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId AND f.ProductId = @ProductId AND f.IsDeleted = 0
JOIN @nonneg n ON n.Slug = p.Slug AND n.EntityFieldName = fd.EntityFieldName
WHERE fd.IsDeleted = 0
  AND (NULLIF(LTRIM(fd.ValidationRulesJson), N'') IS NULL OR (ISJSON(fd.ValidationRulesJson) = 1 AND JSON_VALUE(fd.ValidationRulesJson, '$.min') IS NULL));
PRINT CONCAT('1. fields given min 0: ', @@ROWCOUNT);

/* ---------- 2. PIN code pattern ---------- */
DECLARE @pin nvarchar(max) = N'{"pattern":"^\\d{6}$","message":"Enter a 6-digit PIN code"}';
UPDATE fd SET fd.ModifiedAt = @Now,
    fd.ValidationRulesJson = CASE WHEN NULLIF(LTRIM(fd.ValidationRulesJson), N'') IS NULL OR ISJSON(fd.ValidationRulesJson) <> 1 THEN @pin
         ELSE JSON_MODIFY(JSON_MODIFY(fd.ValidationRulesJson, '$.pattern', JSON_VALUE(@pin, '$.pattern')), '$.message', JSON_VALUE(@pin, '$.message')) END
FROM dbo.PageField fd
JOIN dbo.PageSection s ON s.Id = fd.PageSectionId AND s.IsDeleted = 0
JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId AND p.IsDeleted = 0
JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId AND f.ProductId = @ProductId AND f.IsDeleted = 0
WHERE fd.IsDeleted = 0 AND fd.EntityFieldName = 'Pincode'
  AND (NULLIF(LTRIM(fd.ValidationRulesJson), N'') IS NULL OR ISJSON(fd.ValidationRulesJson) <> 1 OR JSON_VALUE(fd.ValidationRulesJson, '$.pattern') IS NULL);
PRINT CONCAT('2. PIN code fields given a pattern: ', @@ROWCOUNT);

/* ---------- 3. Add Task goes to admin/tasks ---------- */
UPDATE p SET p.WorkflowJson = REPLACE(p.WorkflowJson, N'"route":"tasks"', N'"route":"admin/tasks"'), p.ModifiedAt = @Now
FROM dbo.FeaturePage p JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId AND f.ProductId = @ProductId AND f.IsDeleted = 0
WHERE p.IsDeleted = 0 AND p.Slug = 'tasks/add' AND ISJSON(p.WorkflowJson) = 1 AND p.WorkflowJson LIKE N'%"routeRules"%"route":"tasks"%';
PRINT CONCAT('3. Add Task now routes to admin/tasks: ', @@ROWCOUNT);

/* ---------- 4. Add Apartment leaves the form ---------- */
DECLARE @AptFlow nvarchar(max) = N'{"events":{"OnSave":[{"action":"validatePage"},{"action":"save"},{"action":"evaluateRouting"}]},"routeRules":[{"route":"apartments","replace":true}]}';
UPDATE p SET p.WorkflowJson = @AptFlow, p.ModifiedAt = @Now
FROM dbo.FeaturePage p JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId AND f.ProductId = @ProductId AND f.IsDeleted = 0
WHERE p.IsDeleted = 0 AND p.Slug = 'apartments/add' AND NULLIF(LTRIM(p.WorkflowJson), N'') IS NULL;
PRINT CONCAT('4. Add Apartment routes to My Apartments after saving: ', @@ROWCOUNT);
IF EXISTS (SELECT 1 FROM dbo.FeaturePage p JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId AND f.ProductId = @ProductId
           WHERE p.IsDeleted = 0 AND p.Slug = 'apartments/add' AND NULLIF(LTRIM(p.WorkflowJson), N'') IS NOT NULL AND p.WorkflowJson <> @AptFlow)
    PRINT '4. NOTE: apartments/add already has its own WorkflowJson; left as it is. Add a routeRules entry by hand if it still stays on the form.';

/* ---------- 5. Task time is a Time field in the Admin task lists (FieldType 8) ---------- */
DECLARE @times TABLE (Slug nvarchar(256), Title nvarchar(256));
INSERT @times VALUES ('admin/tasks','Tasks'), ('field-partners/{id}', 'Today''s tasks'), ('field-partners/{id}', 'All tasks');
UPDATE fd SET fd.FieldType = 8, fd.ModifiedAt = @Now
FROM dbo.PageField fd
JOIN dbo.PageSection s ON s.Id = fd.PageSectionId AND s.IsDeleted = 0
JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId AND p.IsDeleted = 0
JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId AND f.ProductId = @ProductId AND f.IsDeleted = 0
JOIN @times t ON t.Slug = p.Slug AND t.Title = s.PageTitle
WHERE fd.IsDeleted = 0 AND fd.EntityFieldName = 'StartTime' AND fd.FieldType = 1;
PRINT CONCAT('5. task time fields made Time fields: ', @@ROWCOUNT);

COMMIT;

SELECT p.Slug, fd.EntityFieldName, fd.FieldType, fd.ValidationRulesJson
FROM dbo.PageField fd JOIN dbo.PageSection s ON s.Id = fd.PageSectionId JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId
JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId AND f.ProductId = @ProductId
WHERE fd.IsDeleted = 0 AND (fd.EntityFieldName = 'Pincode' OR JSON_VALUE(fd.ValidationRulesJson, '$.min') = '0') ORDER BY p.Slug, fd.EntityFieldName;
SELECT p.Slug, p.WorkflowJson FROM dbo.FeaturePage p JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId AND f.ProductId = @ProductId
WHERE p.IsDeleted = 0 AND p.Slug IN ('tasks/add', 'apartments/add');

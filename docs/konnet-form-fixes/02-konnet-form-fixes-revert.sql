/* Undo of 01-konnet-form-fixes.sql (draft rows only; publish Konnet afterwards). Idempotent. Run by hand.
   - min 0 is taken off the seven fields it was added to (a "min":0 someone set by hand on those fields goes too);
     a rules text that is then just {} becomes empty. Other keys are kept.
   - The PIN pattern is NOT removed: konnet-live-check-fixes.sql sets the same rule and it is wanted.
   - Add Task goes back to "tasks"; Add Apartment's WorkflowJson goes back to empty when it is exactly what 01 wrote;
     the three task time fields go back to text boxes (FieldType 1). */
SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
DECLARE @ProductId int = (SELECT Id FROM dbo.Product WHERE Code = 'KONNET' AND IsDeleted = 0);
IF @ProductId IS NULL THROW 50001, 'No live product with code KONNET', 1;
DECLARE @Now datetimeoffset = SYSDATETIMEOFFSET();

BEGIN TRAN;

DECLARE @nonneg TABLE (Slug nvarchar(256), EntityFieldName nvarchar(256));
INSERT @nonneg VALUES ('apartments/add','TotalHouseholds'), ('apartments/add','BookingCharges'), ('apartments/add','BookingWindowDays'),
                      ('apartments/add','MaxVisitorsAllowed'), ('promote/book','Amount'), ('promote/post','BudgetMin'), ('promote/post','BudgetMax');
UPDATE fd SET fd.ModifiedAt = @Now,
    fd.ValidationRulesJson = NULLIF(JSON_MODIFY(fd.ValidationRulesJson, '$.min', NULL), N'{}')
FROM dbo.PageField fd
JOIN dbo.PageSection s ON s.Id = fd.PageSectionId AND s.IsDeleted = 0
JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId AND p.IsDeleted = 0
JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId AND f.ProductId = @ProductId AND f.IsDeleted = 0
JOIN @nonneg n ON n.Slug = p.Slug AND n.EntityFieldName = fd.EntityFieldName
WHERE fd.IsDeleted = 0 AND ISJSON(fd.ValidationRulesJson) = 1 AND JSON_VALUE(fd.ValidationRulesJson, '$.min') = '0';
PRINT CONCAT('min 0 removed from fields: ', @@ROWCOUNT);

UPDATE p SET p.WorkflowJson = REPLACE(p.WorkflowJson, N'"route":"admin/tasks"', N'"route":"tasks"'), p.ModifiedAt = @Now
FROM dbo.FeaturePage p JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId AND f.ProductId = @ProductId AND f.IsDeleted = 0
WHERE p.IsDeleted = 0 AND p.Slug = 'tasks/add' AND p.WorkflowJson LIKE N'%"routeRules"%"route":"admin/tasks"%';
PRINT CONCAT('Add Task routes to tasks again: ', @@ROWCOUNT);

UPDATE p SET p.WorkflowJson = NULL, p.ModifiedAt = @Now
FROM dbo.FeaturePage p JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId AND f.ProductId = @ProductId AND f.IsDeleted = 0
WHERE p.IsDeleted = 0 AND p.Slug = 'apartments/add'
  AND p.WorkflowJson = N'{"events":{"OnSave":[{"action":"validatePage"},{"action":"save"},{"action":"evaluateRouting"}]},"routeRules":[{"route":"apartments","replace":true}]}';
PRINT CONCAT('Add Apartment workflow cleared: ', @@ROWCOUNT);

DECLARE @times TABLE (Slug nvarchar(256), Title nvarchar(256));
INSERT @times VALUES ('admin/tasks','Tasks'), ('field-partners/{id}', 'Today''s tasks'), ('field-partners/{id}', 'All tasks');
UPDATE fd SET fd.FieldType = 1, fd.ModifiedAt = @Now
FROM dbo.PageField fd
JOIN dbo.PageSection s ON s.Id = fd.PageSectionId AND s.IsDeleted = 0
JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId AND p.IsDeleted = 0
JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId AND f.ProductId = @ProductId AND f.IsDeleted = 0
JOIN @times t ON t.Slug = p.Slug AND t.Title = s.PageTitle
WHERE fd.IsDeleted = 0 AND fd.EntityFieldName = 'StartTime' AND fd.FieldType = 8;
PRINT CONCAT('task time fields back to text boxes: ', @@ROWCOUNT);

COMMIT;

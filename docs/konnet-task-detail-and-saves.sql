/* Konnet draft metadata (PlatformDB): task detail page + page-level save and routing for the Add pages.
   Data only, no schema change. Draft rows only: nothing is published. Idempotent (natural keys: feature code,
   page slug, section title, field name; the page JSON is set to the same value each run). One transaction; it
   aborts with no change if KONNET, the partner-tasks feature or a page below is missing.
   Run AFTER 01-konnet-v5-metadata.sql and BEFORE docs/konnet-tasks-rules.sql (its OnRowClick opens this page).

   1. Page "tasks/{id}" in feature partner-tasks, one read-only section "Task details" that loads
      GET /api/product/partnertask/{{Route.id}} as an object. Needs the API of PR 27 (route params, GET by id).
      FieldPartner and Admin may open it, unless they already hold the whole feature.
   2. Page-level SaveConfigJson and WorkflowJson (OnSave + routeRules) for tasks/add, promote/book, promote/post.
      Fields are posted by EntityFieldName, which equals the API property name, so no payloadMap is needed.
      Already in v5 and NOT touched here: onboarding/role, mobile, otp, profile, documents. */
SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;

DECLARE @ProductId int = (SELECT Id FROM dbo.Product WHERE Code = 'KONNET' AND IsDeleted = 0);
IF @ProductId IS NULL THROW 50001, 'No live product with code KONNET', 1;
DECLARE @Now datetimeoffset = SYSDATETIMEOFFSET();
DECLARE @FeatureId int = (SELECT Id FROM dbo.ProductFeature WHERE ProductId = @ProductId AND FeatureCode = 'partner-tasks' AND IsDeleted = 0);
IF @FeatureId IS NULL THROW 50002, 'Feature partner-tasks not found', 1;

BEGIN TRAN;

/* ---------- 1. Task detail page ---------- */
IF NOT EXISTS (SELECT 1 FROM dbo.FeaturePage WHERE ProductFeatureId = @FeatureId AND Slug = 'tasks/{id}' AND IsDeleted = 0)
  INSERT dbo.FeaturePage (ProductFeatureId, Slug, PageTitle, Description, EntityName, DisplayOrder, IsVisible, IsPublic, ShowInMenu,
                          RequiresApproval, IsEditableInStage, IsActive, IsDeleted, CreatedAt)
  VALUES (@FeatureId, 'tasks/{id}', 'Task details', 'One task, opened from My Tasks', 'PartnerTask', 90, 1, 0, 0, 0, 0, 1, 0, @Now);
DECLARE @DetailId int = (SELECT Id FROM dbo.FeaturePage WHERE ProductFeatureId = @FeatureId AND Slug = 'tasks/{id}' AND IsDeleted = 0);

IF NOT EXISTS (SELECT 1 FROM dbo.PageSection WHERE FeaturePageId = @DetailId AND PageTitle = 'Task details' AND IsDeleted = 0)
  INSERT dbo.PageSection (FeaturePageId, PageTitle, EntityName, DisplayOrder, IsVisible, IsPublic, IsActive, IsDeleted, CreatedAt, WorkflowJson)
  VALUES (@DetailId, 'Task details', 'PartnerTask', 1, 1, 0, 1, 0, @Now,
          N'{"events":{"OnLoad":[{"action":"callApi","url":"/api/product/partnertask/{{Route.id}}","httpMethod":"GET","bindAs":"object"}]}}');
DECLARE @SectionId int = (SELECT Id FROM dbo.PageSection WHERE FeaturePageId = @DetailId AND PageTitle = 'Task details' AND IsDeleted = 0);

/* Field types (PageFieldType): 2 Label, 7 Date, 8 Time. Read-only. Names match the HomeTask properties. */
DECLARE @f TABLE (EntityFieldName nvarchar(256), FieldName nvarchar(256), FieldType int, DisplayOrder int, Width int, Row int);
INSERT @f VALUES
 ('Title','Task',2,1,12,1), ('TaskType','Type',2,2,6,2), ('Status','Status',2,3,6,2),
 ('ScheduledDate','Date',7,4,6,3), ('StartTime','Start',8,5,6,3),
 ('Location','Location',2,6,12,4), ('Address','Address',2,7,12,5), ('ApartmentName','Apartment',2,8,12,6);

INSERT dbo.PageField (PageSectionId, FieldName, FieldType, EntityFieldName, DisplayOrder, IsRequired, IsVisible, IsReadOnly, Row, Width, IsActive, IsDeleted, CreatedAt)
SELECT @SectionId, f.FieldName, f.FieldType, f.EntityFieldName, f.DisplayOrder, 0, 1, 1, f.Row, f.Width, 1, 0, @Now
FROM @f f
WHERE NOT EXISTS (SELECT 1 FROM dbo.PageField x WHERE x.PageSectionId = @SectionId AND x.EntityFieldName = f.EntityFieldName AND x.IsDeleted = 0);

/* Access (view): only for roles with no row at all for this feature, so a whole-feature grant is not narrowed. */
INSERT dbo.ProductRoleAccess (ProductRoleId, ProductFeatureId, FeaturePageId, CanEdit, CreatedAt)
SELECT r.Id, @FeatureId, @DetailId, 0, @Now
FROM dbo.ProductRole r
WHERE r.ProductId = @ProductId AND r.IsDeleted = 0 AND r.RoleKey IN ('FieldPartner','Admin')
  AND NOT EXISTS (SELECT 1 FROM dbo.ProductRoleAccess a WHERE a.ProductRoleId = r.Id AND a.ProductFeatureId = @FeatureId AND (a.FeaturePageId IS NULL OR a.FeaturePageId = 0 OR a.FeaturePageId = @DetailId));

/* ---------- 2. Page-level save and routing ---------- */
DECLARE @save TABLE (Slug nvarchar(256) PRIMARY KEY, SaveConfigJson nvarchar(max), WorkflowJson nvarchar(max));
INSERT @save VALUES
 ('tasks/add',
  N'{"mode":"internal","url":"/api/product/partnertask","method":"POST","httpMethod":"POST","payloadSource":"page","successMessage":"Task added"}',
  N'{"events":{"OnSave":[{"action":"validatePage"},{"action":"save"},{"action":"evaluateRouting"}]},"routeRules":[{"route":"tasks","replace":true}]}'),
 ('promote/book',
  N'{"mode":"internal","url":"/api/product/booking","method":"POST","httpMethod":"POST","payloadSource":"page","successMessage":"Booking requested"}',
  N'{"events":{"OnSave":[{"action":"validatePage"},{"action":"save"},{"action":"evaluateRouting"}]},"routeRules":[{"route":"brand/dashboard","replace":true}]}'),
 ('promote/post',
  N'{"mode":"internal","url":"/api/product/promotionpost","method":"POST","httpMethod":"POST","payloadSource":"page","successMessage":"Promotion posted"}',
  N'{"events":{"OnSave":[{"action":"validatePage"},{"action":"save"},{"action":"evaluateRouting"}]},"routeRules":[{"route":"brand/dashboard","replace":true}]}');

DECLARE @missing int = (SELECT COUNT(*) FROM @save s WHERE NOT EXISTS (
  SELECT 1 FROM dbo.FeaturePage pg JOIN dbo.ProductFeature f ON f.Id = pg.ProductFeatureId
  WHERE pg.Slug = s.Slug AND pg.IsDeleted = 0 AND f.ProductId = @ProductId AND f.IsDeleted = 0));
IF @missing > 0 THROW 50003, 'A page to configure (tasks/add, promote/book, promote/post) is missing', 1;

UPDATE pg SET pg.SaveConfigJson = s.SaveConfigJson, pg.WorkflowJson = s.WorkflowJson, pg.ModifiedAt = @Now
FROM dbo.FeaturePage pg
JOIN dbo.ProductFeature f ON f.Id = pg.ProductFeatureId AND f.ProductId = @ProductId AND f.IsDeleted = 0
JOIN @save s ON s.Slug = pg.Slug
WHERE pg.IsDeleted = 0 AND (ISNULL(pg.SaveConfigJson, N'') <> s.SaveConfigJson OR ISNULL(pg.WorkflowJson, N'') <> s.WorkflowJson);

COMMIT;

SELECT pg.Slug, pg.SaveConfigJson, pg.WorkflowJson FROM dbo.FeaturePage pg
JOIN dbo.ProductFeature f ON f.Id = pg.ProductFeatureId AND f.ProductId = @ProductId
WHERE pg.IsDeleted = 0 AND pg.Slug IN ('tasks/{id}','tasks/add','promote/book','promote/post');

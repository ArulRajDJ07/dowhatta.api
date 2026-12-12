/* Undo 01-konnet-v5-metadata.sql (PlatformDB). Puts the Konnet draft back to what v4 was published from.
   Published snapshots are not touched: if v5 was already published, it stays in ApplicationContextSnapshot;
   republish after this to get a version without these changes, or keep org 1 pinned to v4.
   Idempotent; one transaction. Deletes only the rows 01 added (found by the same natural keys). */
SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;

DECLARE @ProductId int = (SELECT Id FROM dbo.Product WHERE Code = 'KONNET' AND IsDeleted = 0);
IF @ProductId IS NULL THROW 50001, 'No live product with code KONNET', 1;
DECLARE @Now datetimeoffset = SYSDATETIMEOFFSET();

BEGIN TRAN;

DECLARE @HomeFeatureId int = (SELECT Id FROM dbo.ProductFeature WHERE ProductId = @ProductId AND FeatureCode = 'partner-home' AND IsDeleted = 0);
DECLARE @homePages TABLE (Id int);
INSERT @homePages SELECT Id FROM dbo.FeaturePage WHERE ProductFeatureId = @HomeFeatureId AND Slug IN ('home/field-partner','home/apartment-partner');

/* 1-2. Home menus, role access, fields, sections, pages, feature */
DELETE FROM dbo.ProductNavigation WHERE ProductId = @ProductId AND NavigationType = 2 AND Route IN ('home/field-partner','home/apartment-partner');
DELETE FROM dbo.ProductRoleAccess WHERE ProductFeatureId = @HomeFeatureId;
DELETE fd FROM dbo.PageField fd JOIN dbo.PageSection s ON s.Id = fd.PageSectionId WHERE s.FeaturePageId IN (SELECT Id FROM @homePages);
DELETE FROM dbo.PageSection WHERE FeaturePageId IN (SELECT Id FROM @homePages);
DELETE FROM dbo.FeaturePage WHERE Id IN (SELECT Id FROM @homePages);
DELETE FROM dbo.ProductFeature WHERE Id = @HomeFeatureId;

/* 3. Role landing routes */
UPDATE dbo.Product SET WorkflowJson = NULLIF(JSON_MODIFY(WorkflowJson, '$.roleLandingRoutes', NULL), N'{}'), ModifiedAt = @Now
WHERE Id = @ProductId AND ISJSON(WorkflowJson) = 1 AND JSON_QUERY(WorkflowJson, '$.roleLandingRoutes') IS NOT NULL;

/* 4. Onboarding: v4 values */
DECLARE @pg TABLE (Slug nvarchar(256), Id int);
INSERT @pg SELECT pg.Slug, pg.Id FROM dbo.FeaturePage pg JOIN dbo.ProductFeature f ON f.Id = pg.ProductFeatureId
WHERE f.ProductId = @ProductId AND pg.IsDeleted = 0
  AND pg.Slug IN ('onboarding/role','onboarding/mobile','onboarding/otp','onboarding/profile','onboarding/documents',
                  'tasks','tasks/add','apartments','apartments/add','availability','availability/bookings','brand/dashboard',
                  'promote','promote/book','promote/post','admin/dashboard');

UPDATE fd SET fd.EntityFieldName = 'RoleId', fd.OptionsJson = N'["Field Partner", "Apartment Partner", "Brand Partner"]', fd.ModifiedAt = @Now
FROM dbo.PageField fd JOIN dbo.PageSection s ON s.Id = fd.PageSectionId
WHERE s.FeaturePageId = (SELECT Id FROM @pg WHERE Slug = 'onboarding/role') AND fd.EntityFieldName = 'RoleKey';

UPDATE fd SET fd.EntityFieldName = 'Otp', fd.ModifiedAt = @Now
FROM dbo.PageField fd JOIN dbo.PageSection s ON s.Id = fd.PageSectionId
WHERE s.FeaturePageId = (SELECT Id FROM @pg WHERE Slug = 'onboarding/otp') AND fd.EntityFieldName = 'Code';

UPDATE pg SET pg.SaveConfigJson = NULL, pg.WorkflowJson = NULL, pg.ModifiedAt = @Now
FROM dbo.FeaturePage pg JOIN @pg x ON x.Id = pg.Id
WHERE x.Slug LIKE 'onboarding/%' AND (pg.SaveConfigJson IS NOT NULL OR pg.WorkflowJson IS NOT NULL)
  AND (pg.WorkflowJson LIKE '%"stage":"onboarding"%' OR pg.WorkflowJson IS NULL);

/* 5. UserDetail entity */
DECLARE @UserEntityId int = (SELECT Id FROM dbo.EntityMetaModel WHERE ProductId = @ProductId AND EntityName = 'UserDetail');
DELETE FROM dbo.EntityPropertyMetaModel WHERE EntityMetaModelId = @UserEntityId;
DELETE FROM dbo.EntityMetaModel WHERE Id = @UserEntityId;

/* 6. Options back to none (v4 had none on these fields) */
DECLARE @opts TABLE (Slug nvarchar(256), EntityFieldName nvarchar(256));
INSERT @opts VALUES ('tasks/add','FieldPartnerId'),('tasks/add','ApartmentId'),('availability','ApartmentId'),('promote/book','BrandId'),
  ('promote/book','ApartmentId'),('promote/book','EventId'),('promote/post','BrandId'),
  ('apartments/add','SupportedEventTypes'),('apartments/add','AllowedPromotions'),('apartments/add','AvailableAmenities');
UPDATE fd SET fd.OptionsJson = NULL, fd.ModifiedAt = @Now
FROM dbo.PageField fd JOIN dbo.PageSection s ON s.Id = fd.PageSectionId JOIN @pg p ON p.Id = s.FeaturePageId
JOIN @opts o ON o.Slug = p.Slug AND o.EntityFieldName = fd.EntityFieldName
WHERE fd.OptionsJson IS NOT NULL;

/* 7-8. Section data sources 01 wrote (only ones that still hold exactly a single callApi to these URLs) */
UPDATE s SET s.WorkflowJson = NULL, s.ModifiedAt = @Now
FROM dbo.PageSection s JOIN @pg p ON p.Id = s.FeaturePageId
WHERE ISJSON(s.WorkflowJson) = 1
  AND JSON_VALUE(s.WorkflowJson, '$.events.OnLoad[0].action') = 'callApi'
  AND JSON_VALUE(s.WorkflowJson, '$.events.OnLoad[0].url') IN ('/api/product/partnertask/mine','/api/product/apartments/mine','/api/product/booking/mine',
                                                              '/api/product/apartments/listed','/api/product/konnet/home/admin')
  AND JSON_QUERY(s.WorkflowJson, '$.events.OnLoad[1]') IS NULL;

COMMIT;
PRINT 'Konnet v5 draft changes removed.';

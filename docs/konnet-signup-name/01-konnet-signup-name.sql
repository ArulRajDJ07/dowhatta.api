/* ARUL'S CHOICE: take it or leave it. Konnet draft metadata (PlatformDB): ask a new Field Partner for their name during sign-up
   (test report #20: the name is never collected, so Profile shows "?", Admin lists people by phone, the header says "Hi, there").
   Data only, no schema change, draft rows only (publish Konnet after), idempotent, one transaction.

   1. New page "onboarding/name" in the onboarding feature (the feature that holds onboarding/vehicle): one section, one
      optional text field "Your name" (EntityFieldName FullName, up to 100 characters). It saves with PATCH /api/product/fieldpartner/me
      {"FullName": ...} as the vehicle and city steps do (the API changes only the fields sent; empty means skip). Open page, like the other
      onboarding pages (no role attached, so publish prints the same PAGES_OPEN_TO_ALL warning, now naming 6 pages).
   2. Sign-up order for a new Field Partner becomes OTP -> name -> vehicle -> city -> documents. Only the first route rule of
      onboarding/otp changes (FieldPartner: onboarding/vehicle becomes onboarding/name); the name page routes on to onboarding/vehicle.
   Not touched: Apartment Partner and Brand Partner sign-up (their name can be set later on "My profile", konnet-role-menus.sql).
   Looks: the page is a plain form, not one of the full-screen choice screens, so check it in a browser at phone size first.
   Undo: 02-konnet-signup-name-revert.sql. */
SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
DECLARE @ProductId int = (SELECT Id FROM dbo.Product WHERE Code = 'KONNET' AND IsDeleted = 0);
IF @ProductId IS NULL THROW 50001, 'No live product with code KONNET', 1;
DECLARE @Now datetimeoffset = SYSDATETIMEOFFSET();
DECLARE @Vehicle int = (SELECT TOP 1 p.Id FROM dbo.FeaturePage p JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId
                        WHERE f.ProductId = @ProductId AND f.IsDeleted = 0 AND p.IsDeleted = 0 AND p.Slug = 'onboarding/vehicle' ORDER BY p.Id);
IF @Vehicle IS NULL THROW 50002, 'Page onboarding/vehicle is missing', 1;
DECLARE @FeatureId int = (SELECT ProductFeatureId FROM dbo.FeaturePage WHERE Id = @Vehicle);
DECLARE @Otp int = (SELECT TOP 1 p.Id FROM dbo.FeaturePage p WHERE p.ProductFeatureId = @FeatureId AND p.Slug = 'onboarding/otp' AND p.IsDeleted = 0 ORDER BY p.Id);
IF @Otp IS NULL THROW 50003, 'Page onboarding/otp is missing', 1;

DECLARE @Save nvarchar(max) = N'{"mode":"internal","url":"/api/product/fieldpartner/me","httpMethod":"PATCH","payloadSource":"page","payloadMap":{"FullName":"FullName"}}';
DECLARE @Flow nvarchar(max) = N'{"stage":"onboarding","events":{"OnSave":[{"action":"validatePage"},{"action":"save"},{"action":"evaluateRouting"}]},"routeRules":[{"when":"true","route":"onboarding/vehicle"}]}';

BEGIN TRAN;
IF NOT EXISTS (SELECT 1 FROM dbo.FeaturePage WHERE ProductFeatureId = @FeatureId AND Slug = 'onboarding/name' AND IsDeleted = 0)
  INSERT dbo.FeaturePage (ProductFeatureId, Slug, PageTitle, Description, EntityName, DisplayOrder, IsVisible, IsPublic, ShowInMenu,
                          RequiresApproval, IsEditableInStage, IsActive, IsDeleted, CreatedAt, SaveConfigJson, WorkflowJson)
  VALUES (@FeatureId, 'onboarding/name', 'Your name', 'Optional: what should we call you?', 'FieldPartner', 25, 1, 0, 0, 0, 0, 1, 0, @Now, @Save, @Flow);
DECLARE @Page int = (SELECT Id FROM dbo.FeaturePage WHERE ProductFeatureId = @FeatureId AND Slug = 'onboarding/name' AND IsDeleted = 0);
UPDATE dbo.FeaturePage SET SaveConfigJson = @Save, WorkflowJson = @Flow, ModifiedAt = @Now
WHERE Id = @Page AND (ISNULL(SaveConfigJson, N'') <> @Save OR ISNULL(WorkflowJson, N'') <> @Flow);

IF NOT EXISTS (SELECT 1 FROM dbo.PageSection WHERE FeaturePageId = @Page AND PageTitle = 'Your name' AND IsDeleted = 0)
  INSERT dbo.PageSection (FeaturePageId, PageTitle, EntityName, DisplayOrder, IsVisible, IsPublic, IsActive, IsDeleted, CreatedAt)
  VALUES (@Page, 'Your name', 'FieldPartner', 1, 1, 0, 1, 0, @Now);
DECLARE @Section int = (SELECT Id FROM dbo.PageSection WHERE FeaturePageId = @Page AND PageTitle = 'Your name' AND IsDeleted = 0);

/* Field type 1 = text. Optional, 100 characters at most. */
IF NOT EXISTS (SELECT 1 FROM dbo.PageField WHERE PageSectionId = @Section AND EntityFieldName = 'FullName' AND IsDeleted = 0)
  INSERT dbo.PageField (PageSectionId, FieldName, FieldType, EntityFieldName, DisplayOrder, IsRequired, IsVisible, IsReadOnly, Row, Width,
                        ValidationRulesJson, IsActive, IsDeleted, CreatedAt)
  VALUES (@Section, 'Your name', 1, 'FullName', 1, 0, 1, 0, 1, 12, N'{"maxLength":100}', 1, 0, @Now);

/* Route: a new Field Partner goes OTP -> name -> vehicle. Only the first rule, and only if it is still the Field Partner rule pointing at vehicle. */
UPDATE dbo.FeaturePage SET WorkflowJson = JSON_MODIFY(WorkflowJson, '$.routeRules[0].route', 'onboarding/name'), ModifiedAt = @Now
WHERE Id = @Otp AND ISJSON(WorkflowJson) = 1
  AND JSON_VALUE(WorkflowJson, '$.routeRules[0].when') LIKE '%FieldPartner%'
  AND JSON_VALUE(WorkflowJson, '$.routeRules[0].route') = 'onboarding/vehicle';
PRINT CONCAT('otp route changed: ', @@ROWCOUNT);
COMMIT;
SELECT JSON_QUERY(WorkflowJson, '$.routeRules') AS OtpRouteRules FROM dbo.FeaturePage WHERE Id = @Otp;

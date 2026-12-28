/* Konnet draft metadata (PlatformDB): Field Partner sign-up as metadata screens (welcome, role, mobile, OTP, vehicle,
   city, documents, complete). Data only, no schema change here (the PanCard column is the EF migration of the same PR).
   Draft rows only: nothing is published. Idempotent: pages, sections and fields are matched by natural keys
   (page slug, section title, entity field name); page JSON and options are set to the same value on every run.
   One transaction; aborts with no change if KONNET, its onboarding feature or one of the existing onboarding pages is missing.

   Order: after 01-konnet-v5-metadata.sql (it creates onboarding/role, mobile, otp, profile, documents). Independent of
   docs/konnet-live-check-fixes.sql (PR 31): different pages, run either first. Deploy the API of this PR first (PanCard
   column, file-id check on PATCH fieldpartner/me, choice extras in the snapshot), then run this, then publish Konnet.
   The file is UTF-8 (a slide has an em dash): run it with sqlcmd -f 65001, or the dash is stored as odd characters.

   What it does
   1. New pages in feature onboarding, open to everyone like the other onboarding pages (no role access is added):
      onboarding/welcome, onboarding/vehicle, onboarding/city, onboarding/complete.
   2. Fields: vehicle (VehicleType, required RadioButton), city (City, required RadioButton); documents gets PanCard and
      ProfilePhoto (required FileUpload) and the existing DrivingLicense field becomes required FileUpload that shows only
      when {{Session.VehicleType}} == 'Bike'.
   3. Choices (OptionsJson) with description, icon, freeText and placeholder for role, vehicle and city.
   4. Every onboarding page gets a "screen" object in WorkflowJson beside stage/events/routeRules, and its save and routing.
      Sign-up flow: welcome > role > mobile > otp > (new Field Partner: vehicle > city > documents > complete) | landing route.
   onboarding/profile is no longer routed to; it is left in place (retire it in Studio when you are happy). The product
   landing route is NOT changed: the web starts at the page whose screen has "start": true (onboarding/welcome). */
SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;

DECLARE @ProductId int = (SELECT Id FROM dbo.Product WHERE Code = 'KONNET' AND IsDeleted = 0);
IF @ProductId IS NULL THROW 50001, 'No live product with code KONNET', 1;
DECLARE @Now datetimeoffset = SYSDATETIMEOFFSET();
DECLARE @FeatureId int = (SELECT Id FROM dbo.ProductFeature WHERE ProductId = @ProductId AND FeatureCode = 'onboarding' AND IsDeleted = 0);
IF @FeatureId IS NULL THROW 50002, 'Feature onboarding not found (run 01-konnet-v5-metadata.sql first)', 1;

DECLARE @RolePageId int = (SELECT TOP 1 Id FROM dbo.FeaturePage WHERE ProductFeatureId = @FeatureId AND Slug = 'onboarding/role' AND IsDeleted = 0);
IF @RolePageId IS NULL THROW 50003, 'Page onboarding/role not found', 1;
IF (SELECT COUNT(*) FROM dbo.FeaturePage WHERE ProductFeatureId = @FeatureId AND IsDeleted = 0
      AND Slug IN ('onboarding/role','onboarding/mobile','onboarding/otp','onboarding/documents')) <> 4
  THROW 50004, 'An existing onboarding page (role, mobile, otp, documents) is missing', 1;

BEGIN TRAN;

/* ---------- 1. New pages (flags copied from onboarding/role so they are as open as the others) ---------- */
DECLARE @newPages TABLE (Slug nvarchar(256), Title nvarchar(256), EntityName nvarchar(256) NULL, DisplayOrder int);
INSERT @newPages VALUES
 ('onboarding/welcome',  'Welcome',          NULL,           0),
 ('onboarding/vehicle',  'Select Vehicle',   'FieldPartner', 35),
 ('onboarding/city',     'Select City',      'FieldPartner', 36),
 ('onboarding/complete', 'Congratulations',  NULL,           90);

INSERT dbo.FeaturePage (ProductFeatureId, Slug, PageTitle, Description, EntityName, DisplayOrder, IsVisible, IsPublic, ShowInMenu,
                        RequiresApproval, IsEditableInStage, IsActive, IsDeleted, CreatedAt)
SELECT @FeatureId, n.Slug, n.Title, n.Title, ISNULL(n.EntityName, r.EntityName), n.DisplayOrder, r.IsVisible, r.IsPublic, 0,
       0, r.IsEditableInStage, 1, 0, @Now
FROM @newPages n
JOIN dbo.FeaturePage r ON r.Id = @RolePageId
WHERE NOT EXISTS (SELECT 1 FROM dbo.FeaturePage pg WHERE pg.ProductFeatureId = @FeatureId AND pg.Slug = n.Slug AND pg.IsDeleted = 0);

DECLARE @pages TABLE (Slug nvarchar(256) PRIMARY KEY, Id int NOT NULL);
INSERT @pages (Slug, Id)
SELECT pg.Slug, pg.Id FROM dbo.FeaturePage pg
WHERE pg.ProductFeatureId = @FeatureId AND pg.IsDeleted = 0
  AND pg.Slug IN ('onboarding/welcome','onboarding/role','onboarding/mobile','onboarding/otp','onboarding/vehicle','onboarding/city','onboarding/documents','onboarding/complete');
IF (SELECT COUNT(*) FROM @pages) <> 8 THROW 50005, 'Expected 8 onboarding pages after creating the new ones', 1;

/* ---------- 1b. Access. After OTP the signed-in user is a Field Partner, and a page that has role rows is "No access"
   to a role without one. Only Field Partners go past OTP, so only they get the pages after it: vehicle, city and
   documents (they save, so edit) and complete (view). Welcome, role, mobile and otp are before sign-in and stay open.
   A role that already has a whole-feature grant or a row for the page is not narrowed; a view-only row on a
   saving page is raised to edit. ---------- */
INSERT dbo.ProductRoleAccess (ProductRoleId, ProductFeatureId, FeaturePageId, CanEdit, CreatedAt)
SELECT r.Id, @FeatureId, p.Id, CASE WHEN p.Slug = 'onboarding/complete' THEN 0 ELSE 1 END, @Now
FROM dbo.ProductRole r
JOIN @pages p ON p.Slug IN ('onboarding/vehicle','onboarding/city','onboarding/documents','onboarding/complete')
WHERE r.ProductId = @ProductId AND r.IsDeleted = 0 AND r.RoleKey = 'FieldPartner'
  AND NOT EXISTS (SELECT 1 FROM dbo.ProductRoleAccess a WHERE a.ProductRoleId = r.Id AND a.ProductFeatureId = @FeatureId AND (a.FeaturePageId IS NULL OR a.FeaturePageId = 0 OR a.FeaturePageId = p.Id));

UPDATE a SET a.CanEdit = 1, a.ModifiedAt = @Now
FROM dbo.ProductRoleAccess a
JOIN dbo.ProductRole r ON r.Id = a.ProductRoleId AND r.ProductId = @ProductId AND r.RoleKey = 'FieldPartner' AND r.IsDeleted = 0
JOIN @pages p ON p.Id = a.FeaturePageId AND p.Slug IN ('onboarding/vehicle','onboarding/city','onboarding/documents')
WHERE a.CanEdit = 0;

/* ---------- 2. Sections and fields ---------- */
DECLARE @newSections TABLE (Slug nvarchar(256), Title nvarchar(256), EntityName nvarchar(256));
INSERT @newSections VALUES ('onboarding/vehicle','Vehicle','FieldPartner'), ('onboarding/city','City','FieldPartner');

INSERT dbo.PageSection (FeaturePageId, PageTitle, EntityName, DisplayOrder, IsVisible, IsPublic, IsActive, IsDeleted, CreatedAt)
SELECT p.Id, s.Title, s.EntityName, 1, 1, 0, 1, 0, @Now
FROM @newSections s JOIN @pages p ON p.Slug = s.Slug
WHERE NOT EXISTS (SELECT 1 FROM dbo.PageSection x WHERE x.FeaturePageId = p.Id AND x.PageTitle = s.Title AND x.IsDeleted = 0);

/* PageFieldType: 22 RadioButton, 30 FileUpload. Section "Documents" already exists (field DrivingLicense). */
DECLARE @fields TABLE (Slug nvarchar(256), Section nvarchar(256), EntityFieldName nvarchar(256), FieldName nvarchar(256), FieldType int,
                       Tooltip nvarchar(500) NULL, OptionsJson nvarchar(max) NULL, ValidationRulesJson nvarchar(max) NULL,
                       RenderCondition nvarchar(1000) NULL, DisplayOrder int);
INSERT @fields VALUES
 ('onboarding/vehicle','Vehicle','VehicleType','Vehicle',22,NULL,N'[{"value":"Bike","text":"Bike","description":"Driving license required","icon":"fa fa-motorcycle"},{"value":"Electric Bike","text":"Electric Bike","icon":"fa fa-charging-station"},{"value":"No Vehicle","text":"No Vehicle","icon":"fa fa-ban"}]',NULL,NULL,1),
 ('onboarding/city','City','City','City',22,NULL,N'[{"value":"Madurai","text":"Madurai"},{"value":"Mumbai","text":"Mumbai"},{"value":"Indore","text":"Indore"},{"value":"Chennai","text":"Chennai"},{"value":"Other","text":"Other","description":"(Enter manually)","freeText":true,"placeholder":"Enter your city"}]',NULL,NULL,1),
 ('onboarding/documents','Documents','PanCard','PAN Card',30,N'PAN card required',N'{"icon":"fa fa-id-card","accept":"image/jpeg,image/png,application/pdf"}',N'{"accept":[".jpg",".jpeg",".png",".pdf"],"maxSizeMb":5}',NULL,1),
 ('onboarding/documents','Documents','ProfilePhoto','Upload Photo',30,N'Clear photo required',N'{"icon":"fa fa-camera","accept":"image/jpeg,image/png"}',N'{"accept":[".jpg",".jpeg",".png"],"maxSizeMb":5}',NULL,2),
 ('onboarding/documents','Documents','DrivingLicense','Driving License',30,N'Driving license required',N'{"icon":"fa fa-id-card","accept":"image/jpeg,image/png,application/pdf"}',N'{"accept":[".jpg",".jpeg",".png",".pdf"],"maxSizeMb":5}',N'{{Session.VehicleType}} == ''Bike''',3);


INSERT dbo.PageField (PageSectionId, FieldName, FieldType, EntityFieldName, Tooltip, OptionsJson, ValidationRulesJson, RenderConditionExpression,
                      DisplayOrder, IsRequired, IsVisible, IsReadOnly, Row, Width, IsActive, IsDeleted, CreatedAt)
SELECT s.Id, f.FieldName, f.FieldType, f.EntityFieldName, f.Tooltip, f.OptionsJson, f.ValidationRulesJson, f.RenderCondition,
       f.DisplayOrder, 1, 1, 0, f.DisplayOrder, 12, 1, 0, @Now
FROM @fields f
JOIN @pages p ON p.Slug = f.Slug
JOIN dbo.PageSection s ON s.FeaturePageId = p.Id AND s.PageTitle = f.Section AND s.IsDeleted = 0
WHERE NOT EXISTS (SELECT 1 FROM dbo.PageField x WHERE x.PageSectionId = s.Id AND x.EntityFieldName = f.EntityFieldName AND x.IsDeleted = 0);

/* Fields that already existed (DrivingLicense; VehicleType/City do not exist on these pages): bring them to the same state. */
UPDATE fd SET fd.FieldName = f.FieldName, fd.FieldType = f.FieldType, fd.Tooltip = f.Tooltip, fd.OptionsJson = f.OptionsJson,
              fd.ValidationRulesJson = f.ValidationRulesJson, fd.RenderConditionExpression = f.RenderCondition,
              fd.DisplayOrder = f.DisplayOrder, fd.IsRequired = 1, fd.IsVisible = 1, fd.ModifiedAt = @Now
FROM @fields f
JOIN @pages p ON p.Slug = f.Slug
JOIN dbo.PageSection s ON s.FeaturePageId = p.Id AND s.PageTitle = f.Section AND s.IsDeleted = 0
JOIN dbo.PageField fd ON fd.PageSectionId = s.Id AND fd.EntityFieldName = f.EntityFieldName AND fd.IsDeleted = 0
WHERE ISNULL(fd.FieldName, N'') <> f.FieldName OR fd.FieldType <> f.FieldType OR ISNULL(fd.Tooltip, N'') <> ISNULL(f.Tooltip, N'')
   OR ISNULL(fd.OptionsJson, N'') <> ISNULL(f.OptionsJson, N'') OR ISNULL(fd.ValidationRulesJson, N'') <> ISNULL(f.ValidationRulesJson, N'')
   OR ISNULL(fd.RenderConditionExpression, N'') <> ISNULL(f.RenderCondition, N'') OR ISNULL(fd.DisplayOrder, -1) <> f.DisplayOrder
   OR fd.IsRequired = 0 OR fd.IsVisible = 0;

/* Label only: the mobile field is bound by EntityFieldName PhoneNumber, so renaming "Phone number" changes nothing else. */
UPDATE fd SET fd.FieldName = N'Mobile Number', fd.ModifiedAt = @Now
FROM dbo.PageField fd
JOIN dbo.PageSection s ON s.Id = fd.PageSectionId AND s.IsDeleted = 0
JOIN dbo.FeaturePage pg ON pg.Id = s.FeaturePageId AND pg.Slug = 'onboarding/mobile'
WHERE fd.IsDeleted = 0 AND fd.EntityFieldName = 'PhoneNumber' AND ISNULL(fd.FieldName, N'') <> N'Mobile Number';

/* ---------- 3. Role choices (the field exists since v5) ---------- */
UPDATE fd SET fd.OptionsJson = N'[{"value":"FieldPartner","text":"Field Partner","description":"Work on the ground and connect with local places","icon":"fa fa-user-tie"},{"value":"ApartmentPartner","text":"Apartment Partner","description":"List your apartment or society to host promotions","icon":"fa fa-building"},{"value":"BrandPartner","text":"Brand Partner","description":"Create campaigns and promote your brand locally","icon":"fa fa-bullhorn"}]', fd.ModifiedAt = @Now
FROM dbo.PageField fd
JOIN dbo.PageSection s ON s.Id = fd.PageSectionId AND s.IsDeleted = 0
WHERE s.FeaturePageId = @RolePageId AND fd.IsDeleted = 0 AND fd.EntityFieldName = 'RoleKey'
  AND ISNULL(fd.OptionsJson, N'') <> N'[{"value":"FieldPartner","text":"Field Partner","description":"Work on the ground and connect with local places","icon":"fa fa-user-tie"},{"value":"ApartmentPartner","text":"Apartment Partner","description":"List your apartment or society to host promotions","icon":"fa fa-building"},{"value":"BrandPartner","text":"Brand Partner","description":"Create campaigns and promote your brand locally","icon":"fa fa-bullhorn"}]';

/* ---------- 4. Screens, save and routing of every onboarding page ---------- */
DECLARE @screens TABLE (Slug nvarchar(256) PRIMARY KEY, SaveConfigJson nvarchar(max) NULL, WorkflowJson nvarchar(max) NOT NULL);
INSERT @screens VALUES
 ('onboarding/welcome',
  NULL,
  N'{"stage":"onboarding","screen":{"kind":"slides","start":true,"logo":"images/pictures/Konnent_Logo.png","slides":[{"title":"Welcome to","highlight":"KONNET","description":"Connecting Brands with Real People","image":"images/pictures/Konnect_getstarted_1.png","buttonText":"Next"},{"title":"Promote Your\nBrand Locally","description":"Reach people in apartments, schools & local communities","image":"images/pictures/Konnect_getstarted_2.png","buttonText":"Next"},{"title":"List Your\nSpace","description":"Apartments, schools & restaurants can host promotions","image":"images/pictures/Konnect_getstarted_3.png","buttonText":"Next"},{"title":"Simple &\nPowerful","description":"Brands create campaigns → Places host → People engage","image":"images/pictures/Konnect_getstarted_4.png","buttonText":"Next"},{"title":"Start Connecting","description":"Grow your brand or earn from your space","image":"images/pictures/Konnect_getstarted_5.png","buttonText":"Get Started"},{"title":"Join as a Partner","description":"Choose your role — Field, Apartment, or Brand Partner","image":"images/pictures/Konnect_getstarted_6.png","buttonText":"Login / Register"}]},"events":{"OnSave":[{"action":"evaluateRouting"}]},"routeRules":[{"when":"true","route":"onboarding/role"}]}'),
 ('onboarding/role',
  NULL,
  N'{"stage":"onboarding","screen":{"kind":"choice","autoSubmit":true,"title":"Choose Your Role","description":"Select the role that best describes you to get started","background":"images/pictures/Konnect_getstarted_10.png"},"events":{"OnSave":[{"action":"validatePage"},{"action":"setValue","target":"Session.RoleKey","value":"{{Fields.RoleKey}}"},{"action":"evaluateRouting"}]},"routeRules":[{"when":"true","route":"onboarding/mobile"}]}'),
 ('onboarding/mobile',
  N'{"mode":"external","api":"platform","url":"/api/platform/onboarding/otp/send","httpMethod":"POST","payloadSource":"page","payloadMap":{"phoneNumber":"PhoneNumber"}}',
  N'{"stage":"onboarding","screen":{"kind":"mobile","header":{"FieldPartner":"Field Partner Registration","ApartmentPartner":"Apartment Partner Registration","BrandPartner":"Brand Partner Registration","*":"Registration"},"title":"Enter Mobile","description":"Enter your mobile number to continue","background":"images/pictures/Konnect_getstarted_10.png","countryCode":"+91","submitText":"Get OTP","note":"Your mobile number is safe and secure with us.","step":1,"steps":6},"events":{"OnSave":[{"action":"validatePage"},{"action":"save"},{"action":"setValue","target":"Session.PhoneNumber","value":"{{Fields.PhoneNumber}}"},{"action":"evaluateRouting"}]},"routeRules":[{"when":"true","route":"onboarding/otp"}]}'),
 ('onboarding/otp',
  N'{"mode":"external","api":"platform","url":"/api/platform/onboarding/otp/verify","httpMethod":"POST","payloadSource":"page","payloadMap":{"phoneNumber":"{{Session.PhoneNumber}}","code":"Code","productId":"{{Product.ProductId}}","roleKey":"{{Session.RoleKey}}"}}',
  N'{"stage":"onboarding","screen":{"kind":"otp","header":{"FieldPartner":"Field Partner Registration","ApartmentPartner":"Apartment Partner Registration","BrandPartner":"Brand Partner Registration","*":"Registration"},"title":"OTP Verification","description":"Enter the 6-digit code sent to","background":"images/pictures/Konnect_getstarted_10.png","phone":"{{Session.PhoneNumber}}","countryCode":"+91","resend":{"seconds":30,"api":"platform","url":"/api/platform/onboarding/otp/send","httpMethod":"POST","payload":{"phoneNumber":"{{Session.PhoneNumber}}"}},"submitText":"Verify OTP","note":"Please check your SMS for the verification code","step":2,"steps":6},"events":{"OnSave":[{"action":"validatePage"},{"action":"save"},{"action":"setValue","target":"Session.Token","value":"{{Result.token}}"},{"action":"setValue","target":"Session.RefreshToken","value":"{{Result.refreshToken}}"},{"action":"reloadRuntimeContext"},{"action":"evaluateRouting"}]},"routeRules":[{"when":"{{Result.isNewUser}} == true && {{Result.roleKey}} == ''FieldPartner''","route":"onboarding/vehicle"},{"when":"true","route":"{{Runtime.landingRoute}}"}]}'),
 ('onboarding/vehicle',
  N'{"mode":"internal","url":"/api/product/fieldpartner/me","httpMethod":"PATCH","payloadSource":"page","payloadMap":{"VehicleType":"VehicleType"}}',
  N'{"stage":"onboarding","screen":{"kind":"choice","header":{"FieldPartner":"Field Partner Registration","ApartmentPartner":"Apartment Partner Registration","BrandPartner":"Brand Partner Registration","*":"Registration"},"title":"Select Vehicle","description":"Choose the vehicle you use","background":"images/pictures/Konnect_getstarted_10.png","submitText":"Next","step":3,"steps":6},"events":{"OnSave":[{"action":"validatePage"},{"action":"save"},{"action":"setValue","target":"Session.VehicleType","value":"{{Fields.VehicleType}}"},{"action":"evaluateRouting"}]},"routeRules":[{"when":"true","route":"onboarding/city"}]}'),
 ('onboarding/city',
  N'{"mode":"internal","url":"/api/product/fieldpartner/me","httpMethod":"PATCH","payloadSource":"page","payloadMap":{"City":"City"}}',
  N'{"stage":"onboarding","screen":{"kind":"choice","header":{"FieldPartner":"Field Partner Registration","ApartmentPartner":"Apartment Partner Registration","BrandPartner":"Brand Partner Registration","*":"Registration"},"title":"Select City","description":"Choose your working city","background":"images/pictures/Konnect_getstarted_10.png","submitText":"Next","step":4,"steps":6},"events":{"OnSave":[{"action":"validatePage"},{"action":"save"},{"action":"evaluateRouting"}]},"routeRules":[{"when":"true","route":"onboarding/documents"}]}'),
 ('onboarding/documents',
  N'{"mode":"internal","url":"/api/product/fieldpartner/me","httpMethod":"PATCH","payloadSource":"page","payloadMap":{"PanCard":"PanCard","ProfilePhoto":"ProfilePhoto","DrivingLicense":"DrivingLicense"}}',
  N'{"stage":"onboarding","screen":{"kind":"documents","header":{"FieldPartner":"Field Partner Registration","ApartmentPartner":"Apartment Partner Registration","BrandPartner":"Brand Partner Registration","*":"Registration"},"title":"Documents Upload","description":"Upload required documents","background":"images/pictures/Konnect_getstarted_10.png","submitText":"Next","note":"Your documents are safe and secure with us.","step":5,"steps":6},"events":{"OnSave":[{"action":"validatePage"},{"action":"save"},{"action":"evaluateRouting"}]},"routeRules":[{"when":"true","route":"onboarding/complete"}]}'),
 ('onboarding/complete',
  NULL,
  N'{"stage":"onboarding","screen":{"kind":"complete","header":{"FieldPartner":"Field Partner Registration","ApartmentPartner":"Apartment Partner Registration","BrandPartner":"Brand Partner Registration","*":"Registration"},"title":"Congratulations!","description":"Your profile is under review.\nWe will notify you once approved.","background":"images/pictures/Konnect_getstarted_9.png","submitText":"Done","step":6,"steps":6},"events":{"OnSave":[{"action":"evaluateRouting"}]},"routeRules":[{"when":"true","route":"{{Runtime.landingRoute}}"}]}');

IF EXISTS (SELECT 1 FROM @screens WHERE ISJSON(WorkflowJson) <> 1 OR (SaveConfigJson IS NOT NULL AND ISJSON(SaveConfigJson) <> 1))
  THROW 50006, 'A generated JSON value is not valid', 1;

UPDATE pg SET pg.SaveConfigJson = s.SaveConfigJson, pg.WorkflowJson = s.WorkflowJson, pg.ModifiedAt = @Now
FROM dbo.FeaturePage pg JOIN @pages p ON p.Id = pg.Id JOIN @screens s ON s.Slug = p.Slug
WHERE ISNULL(pg.SaveConfigJson, N'') <> ISNULL(s.SaveConfigJson, N'') OR ISNULL(pg.WorkflowJson, N'') <> s.WorkflowJson;

COMMIT;

SELECT pg.Slug, pg.DisplayOrder, LEN(pg.WorkflowJson) AS WorkflowChars, pg.SaveConfigJson
FROM dbo.FeaturePage pg JOIN @pages p ON p.Id = pg.Id ORDER BY pg.Slug;
SELECT pg.Slug, fd.EntityFieldName, fd.FieldType, fd.IsRequired, fd.RenderConditionExpression
FROM dbo.PageField fd JOIN dbo.PageSection s ON s.Id = fd.PageSectionId JOIN @pages p ON p.Id = s.FeaturePageId JOIN dbo.FeaturePage pg ON pg.Id = p.Id
WHERE fd.IsDeleted = 0 ORDER BY pg.Slug, fd.DisplayOrder;

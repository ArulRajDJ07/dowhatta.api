/* Konnet draft metadata (PlatformDB): the Admin's Field Partners list with pictures and an "Add Field Partner" button, and
   a short "Add Field Partner" page that saves through POST api/product/fieldpartner/add.
   Needs the Product API of this PR (GET fieldpartner/list, POST fieldpartner/add, profile picture read rule) and, for the
   button and pictures, the dowhatta.web PR with list.viewAll style "button" and the file picture on cards.
   Data only, nothing published, idempotent, one transaction; prints the BEFORE values first. NOT APPLIED anywhere: applying needs Arul's yes.
   - Page "field-partners", section "Partner list": loads GET /api/product/fieldpartner/list (Admin only; name, mobile, city,
     vehicle, status and the picture's file id, never documents or bank details), search box, the Konnet Admin card look,
     an "Add Field Partner" button beside the title (list.viewAll with "style":"button"), and a read-only Photo value.
   - Page "field-partners/add": saves with POST /api/product/fieldpartner/add, then goes back to the list. Only what an Admin
     can know is asked: full name, mobile number, email, city, PIN code, address, vehicle type and a profile photo.
     Date of birth, gender, vehicle number, licence, Aadhaar, RC book, bank and emergency contact are hidden (IsVisible = 0):
     the partner gives them after signing in with the same mobile number, and licences/PAN stay private.
   - The profile photo field moves from the "Documents" section to "Personal"; its rule tags the upload as entity FieldPartner. */
SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;

DECLARE @ProductId int = (SELECT Id FROM dbo.Product WHERE Code = 'KONNET' AND IsDeleted = 0);
IF @ProductId IS NULL THROW 50001, 'No live product with code KONNET', 1;
DECLARE @Now datetimeoffset = SYSDATETIMEOFFSET();

DECLARE @List int = (SELECT TOP 1 p.Id FROM dbo.FeaturePage p JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId
                     WHERE f.ProductId = @ProductId AND p.Slug = 'field-partners' AND p.IsDeleted = 0 ORDER BY p.Id);
DECLARE @Add int  = (SELECT TOP 1 p.Id FROM dbo.FeaturePage p JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId
                     WHERE f.ProductId = @ProductId AND p.Slug = 'field-partners/add' AND p.IsDeleted = 0 ORDER BY p.Id);
IF @List IS NULL THROW 50002, 'The Field Partners page (field-partners) is missing', 1;
IF @Add IS NULL THROW 50003, 'The Add Field Partner page (field-partners/add) is missing', 1;
DECLARE @ListSection int = (SELECT TOP 1 Id FROM dbo.PageSection WHERE FeaturePageId = @List AND PageTitle = 'Partner list' AND IsDeleted = 0 ORDER BY Id);
DECLARE @Personal int = (SELECT TOP 1 Id FROM dbo.PageSection WHERE FeaturePageId = @Add AND PageTitle = 'Personal' AND IsDeleted = 0 ORDER BY Id);
DECLARE @Documents int = (SELECT TOP 1 Id FROM dbo.PageSection WHERE FeaturePageId = @Add AND PageTitle = 'Documents' AND IsDeleted = 0 ORDER BY Id);
IF @ListSection IS NULL THROW 50004, 'The Partner list section is missing', 1;
IF @Personal IS NULL OR @Documents IS NULL THROW 50005, 'The Personal or Documents section of Add Field Partner is missing', 1;

DECLARE @ListWorkflow nvarchar(max) = N'{"events":{"OnLoad":[{"action":"callApi","url":"/api/product/fieldpartner/list","httpMethod":"GET","bindAs":"list"}]},'
  + N'"list":{"search":true,"emptyText":"No field partners yet","viewAll":{"label":"Add Field Partner","route":"field-partners/add","style":"button"}},'
  + N'"section":{"cssClass":"konnet-admin konnet-panel"}}';
DECLARE @AddSave nvarchar(max) = N'{"mode":"internal","url":"/api/product/fieldpartner/add","method":"POST","httpMethod":"POST","payloadSource":"page","successMessage":"Field partner added"}';
DECLARE @AddWorkflow nvarchar(max) = N'{"events":{"OnSave":[{"action":"validatePage"},{"action":"save"},{"action":"evaluateRouting"}]},"routeRules":[{"route":"field-partners","replace":true}]}';
DECLARE @PhotoRules nvarchar(max) = N'{"accept":".jpg,.png","entity":"FieldPartner"}';
IF ISJSON(@ListWorkflow) <> 1 OR ISJSON(@AddSave) <> 1 OR ISJSON(@AddWorkflow) <> 1 OR ISJSON(@PhotoRules) <> 1 THROW 50006, 'A JSON value is not valid', 1;

/* Show what is there now, so the revert can put exactly that back (paste into 02-revert.sql if it is not the values named there). */
SELECT 'BEFORE: Partner list WorkflowJson' AS What, WorkflowJson AS Value FROM dbo.PageSection WHERE Id = @ListSection
UNION ALL SELECT 'BEFORE: Add Field Partner SaveConfigJson', SaveConfigJson FROM dbo.FeaturePage WHERE Id = @Add
UNION ALL SELECT 'BEFORE: Add Field Partner WorkflowJson', WorkflowJson FROM dbo.FeaturePage WHERE Id = @Add;

/* Stop rather than overwrite something unexpected. Only these exact values are accepted besides empty and ours (read from dev before
   the first test run; they are what main holds): the Partner list that loads GET /api/product/fieldpartner/GetAll with the konnet-admin
   class, and the Add Field Partner save config that POSTs every field to /api/product/fieldpartner, with no page workflow. */
DECLARE @MainListWorkflow nvarchar(max) = N'{"events":{"OnLoad":[{"action":"callApi","url":"/api/product/fieldpartner/GetAll","httpMethod":"GET","bindAs":"list"}]},"list":{"search":true},"section":{"cssClass":"konnet-admin"}}';
DECLARE @MainAddSave nvarchar(max) = N'{"mode":"internal","url":"/api/product/fieldpartner","httpMethod":"POST","payloadSource":"page","payloadMap":{"FullName":"FullName","MobileNumber":"MobileNumber","EmailAddress":"EmailAddress","DateOfBirth":"DateOfBirth","Gender":"Gender","CurrentAddress":"CurrentAddress","City":"City","Pincode":"Pincode","VehicleType":"VehicleType","VehicleNumber":"VehicleNumber","DriversLicenseNumber":"DriversLicenseNumber","ProfilePhoto":"ProfilePhoto","AadharFront":"AadharFront","AadharBack":"AadharBack","DrivingLicense":"DrivingLicense","RCBook":"RCBook","AccountHolderName":"AccountHolderName","BankName":"BankName","AccountNumber":"AccountNumber","IFSCCode":"IFSCCode","EmergencyContactNumber":"EmergencyContactNumber"}}';
IF EXISTS (SELECT 1 FROM dbo.PageSection WHERE Id = @ListSection AND WorkflowJson IS NOT NULL AND WorkflowJson NOT IN (@ListWorkflow, @MainListWorkflow))
  THROW 50007, 'The Partner list section has a WorkflowJson this script does not know; read the BEFORE row above before running it', 1;
IF EXISTS (SELECT 1 FROM dbo.FeaturePage WHERE Id = @Add AND (
      (SaveConfigJson IS NOT NULL AND SaveConfigJson NOT IN (@AddSave, @MainAddSave))
   OR (WorkflowJson IS NOT NULL AND WorkflowJson <> @AddWorkflow)))
  THROW 50008, 'The Add Field Partner page has a save config this script does not know; read the BEFORE rows above before running it', 1;

BEGIN TRAN;

/* 1. The list: data source, search, button, look. */
UPDATE dbo.PageSection SET WorkflowJson = @ListWorkflow, ModifiedAt = @Now WHERE Id = @ListSection AND ISNULL(WorkflowJson, N'') <> @ListWorkflow;

/* Photo (read-only, a picture on the card), first. */
INSERT dbo.PageField (PageSectionId, FieldName, FieldType, EntityFieldName, DisplayOrder, IsRequired, IsVisible, IsReadOnly, Row, Width, IsActive, IsDeleted, CreatedAt)
SELECT @ListSection, 'Photo', 34, 'ProfilePhoto', 0, 0, 1, 1, 1, 3, 1, 0, @Now
WHERE NOT EXISTS (SELECT 1 FROM dbo.PageField x WHERE x.PageSectionId = @ListSection AND x.EntityFieldName = 'ProfilePhoto' AND x.IsDeleted = 0);

/* 2. Add Field Partner: save, then back to the list. */
UPDATE dbo.FeaturePage SET SaveConfigJson = @AddSave, WorkflowJson = @AddWorkflow, ModifiedAt = @Now
WHERE Id = @Add AND (ISNULL(SaveConfigJson, N'') <> @AddSave OR ISNULL(WorkflowJson, N'') <> @AddWorkflow);

/* Hide what an Admin can't know (the partner gives it after signing in); nothing is deleted. */
UPDATE fd SET fd.IsVisible = 0, fd.IsRequired = 0, fd.ModifiedAt = @Now
FROM dbo.PageField fd JOIN dbo.PageSection s ON s.Id = fd.PageSectionId
WHERE s.FeaturePageId = @Add AND s.IsDeleted = 0 AND fd.IsDeleted = 0 AND fd.IsVisible = 1
  AND fd.EntityFieldName IN ('DateOfBirth', 'Gender', 'VehicleNumber', 'DriversLicenseNumber', 'AadharFront', 'AadharBack', 'DrivingLicense', 'RCBook',
                             'AccountHolderName', 'BankName', 'AccountNumber', 'IFSCCode', 'EmergencyContactNumber');
UPDATE dbo.PageSection SET IsVisible = 0, ModifiedAt = @Now
WHERE FeaturePageId = @Add AND IsDeleted = 0 AND IsVisible = 1 AND PageTitle IN ('Documents', 'Bank', 'Emergency contact');

/* The profile photo moves to Personal, last. Its upload is tagged FieldPartner / ProfilePhoto. */
DECLARE @Last int = ISNULL((SELECT MAX(DisplayOrder) FROM dbo.PageField WHERE PageSectionId = @Personal AND IsDeleted = 0), 0);
UPDATE dbo.PageField SET PageSectionId = @Personal, FieldName = 'Profile photo', DisplayOrder = @Last + 1, Row = @Last + 1, Width = 12, IsVisible = 1, IsRequired = 0,
       ValidationRulesJson = @PhotoRules, ModifiedAt = @Now
WHERE PageSectionId = @Documents AND EntityFieldName = 'ProfilePhoto' AND IsDeleted = 0;

/* The mobile number is how the partner signs in later: say so. */
UPDATE fd SET fd.Tooltip = N'The partner signs in with this number (OTP). Include the country code, e.g. 919876543210.', fd.ModifiedAt = @Now
FROM dbo.PageField fd WHERE fd.PageSectionId = @Personal AND fd.EntityFieldName = 'MobileNumber' AND fd.IsDeleted = 0 AND ISNULL(fd.Tooltip, N'') = N'';

COMMIT;

SELECT pg.Slug, s.PageTitle, s.IsVisible AS SectionVisible, fd.DisplayOrder, fd.EntityFieldName, fd.FieldType, fd.IsVisible, fd.IsRequired
FROM dbo.FeaturePage pg JOIN dbo.PageSection s ON s.FeaturePageId = pg.Id AND s.IsDeleted = 0
LEFT JOIN dbo.PageField fd ON fd.PageSectionId = s.Id AND fd.IsDeleted = 0
WHERE pg.Id IN (@List, @Add) ORDER BY pg.Slug, s.DisplayOrder, fd.DisplayOrder;

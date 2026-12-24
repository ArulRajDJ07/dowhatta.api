/* Undo of 01-konnet-admin-partners.sql (run by hand, Konnet only). Puts the two pages back as main had them (the exact values read from
   dev before the first test run), never blank:
   - Partner list: the GetAll list with the konnet-admin class.
   - Add Field Partner: the save config that POSTs every field to /api/product/fieldpartner, and no page workflow (NULL).
   Also: every hidden field and section visible again, the profile photo back in "Documents". Fields that were hidden before 01 ran would
   become visible too (none in v5). Pages and sections are found by slug and title, not by id. */
SET XACT_ABORT ON;
DECLARE @ProductId int = (SELECT Id FROM dbo.Product WHERE Code = 'KONNET' AND IsDeleted = 0);
IF @ProductId IS NULL THROW 50001, 'No live product with code KONNET', 1;
DECLARE @Now datetimeoffset = SYSDATETIMEOFFSET();
DECLARE @PriorListWorkflow nvarchar(max) = N'{"events":{"OnLoad":[{"action":"callApi","url":"/api/product/fieldpartner/GetAll","httpMethod":"GET","bindAs":"list"}]},"list":{"search":true},"section":{"cssClass":"konnet-admin"}}';
DECLARE @PriorAddSave nvarchar(max) = N'{"mode":"internal","url":"/api/product/fieldpartner","httpMethod":"POST","payloadSource":"page","payloadMap":{"FullName":"FullName","MobileNumber":"MobileNumber","EmailAddress":"EmailAddress","DateOfBirth":"DateOfBirth","Gender":"Gender","CurrentAddress":"CurrentAddress","City":"City","Pincode":"Pincode","VehicleType":"VehicleType","VehicleNumber":"VehicleNumber","DriversLicenseNumber":"DriversLicenseNumber","ProfilePhoto":"ProfilePhoto","AadharFront":"AadharFront","AadharBack":"AadharBack","DrivingLicense":"DrivingLicense","RCBook":"RCBook","AccountHolderName":"AccountHolderName","BankName":"BankName","AccountNumber":"AccountNumber","IFSCCode":"IFSCCode","EmergencyContactNumber":"EmergencyContactNumber"}}';
DECLARE @PriorAddWorkflow nvarchar(max) = NULL;
DECLARE @List int = (SELECT TOP 1 p.Id FROM dbo.FeaturePage p JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId WHERE f.ProductId = @ProductId AND p.Slug = 'field-partners' AND p.IsDeleted = 0 ORDER BY p.Id);
DECLARE @Add int  = (SELECT TOP 1 p.Id FROM dbo.FeaturePage p JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId WHERE f.ProductId = @ProductId AND p.Slug = 'field-partners/add' AND p.IsDeleted = 0 ORDER BY p.Id);
DECLARE @ListSection int = (SELECT TOP 1 Id FROM dbo.PageSection WHERE FeaturePageId = @List AND PageTitle = 'Partner list' AND IsDeleted = 0 ORDER BY Id);
DECLARE @Personal int = (SELECT TOP 1 Id FROM dbo.PageSection WHERE FeaturePageId = @Add AND PageTitle = 'Personal' AND IsDeleted = 0 ORDER BY Id);
DECLARE @Documents int = (SELECT TOP 1 Id FROM dbo.PageSection WHERE FeaturePageId = @Add AND PageTitle = 'Documents' AND IsDeleted = 0 ORDER BY Id);
IF @ListSection IS NULL OR @Personal IS NULL OR @Documents IS NULL THROW 50002, 'A page section is missing', 1;

BEGIN TRAN;
UPDATE dbo.PageSection SET WorkflowJson = @PriorListWorkflow, ModifiedAt = @Now WHERE Id = @ListSection;
UPDATE dbo.PageField SET IsDeleted = 1, ModifiedAt = @Now WHERE PageSectionId = @ListSection AND EntityFieldName = 'ProfilePhoto' AND FieldName = 'Photo' AND IsDeleted = 0;
UPDATE dbo.FeaturePage SET SaveConfigJson = @PriorAddSave, WorkflowJson = @PriorAddWorkflow, ModifiedAt = @Now WHERE Id = @Add;
UPDATE dbo.PageField SET PageSectionId = @Documents, FieldName = 'Profile photo', DisplayOrder = 1, Row = 1, Width = 6, ValidationRulesJson = NULL, ModifiedAt = @Now
WHERE PageSectionId = @Personal AND EntityFieldName = 'ProfilePhoto' AND IsDeleted = 0;
UPDATE fd SET fd.IsVisible = 1, fd.ModifiedAt = @Now FROM dbo.PageField fd JOIN dbo.PageSection s ON s.Id = fd.PageSectionId
WHERE s.FeaturePageId = @Add AND fd.IsDeleted = 0 AND fd.IsVisible = 0;
UPDATE dbo.PageSection SET IsVisible = 1, ModifiedAt = @Now WHERE FeaturePageId = @Add AND IsDeleted = 0 AND IsVisible = 0;
UPDATE dbo.PageField SET Tooltip = NULL, ModifiedAt = @Now WHERE PageSectionId = @Personal AND EntityFieldName = 'MobileNumber' AND Tooltip LIKE N'The partner signs in with this number%';
COMMIT;

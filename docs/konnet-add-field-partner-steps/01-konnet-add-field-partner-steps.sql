/* Konnet draft metadata (PlatformDB): "Add Field Partner" as a step-by-step form, like Add Apartment.
   Steps: 1 Personal (name, mobile, email), 2 Address (address, city, PIN code), 3 Vehicle (vehicle type), 4 Photo (profile photo).
   Needs: the dowhatta.web stepped form ({"form":{"steps":true}}, already on main, used by apartments/add) and docs/admin-partners/01
   already run, at least its Add Field Partner half (the fields and sections an Admin can't know are hidden and the photo sits in Personal); stops if the
   photo is not in Personal. The list half of admin-partners/01 is NOT needed and must not be run on a database whose field-partners list loads
   konnet/partners (as dowhatta-plarform does): it would stop at its own "Partner list" check. Tested on a copy that matches the live draft.
   Data only: no schema change, nothing published, idempotent, one transaction. NOT APPLIED anywhere: applying needs Arul's yes.
   - Section "Personal" keeps its title (the admin-partners scripts find it by that title) and keeps name, mobile and email.
   - New section "Address" takes Current address, City and PIN code; new section "Photo" takes the profile photo.
   - Vehicle becomes step 3; the hidden Documents, Bank and Emergency contact sections move after the steps (still hidden).
   - The page workflow gets "form":{"steps":true}; OnSave steps and routeRules stay as they are.
   Undo: 02-konnet-add-field-partner-steps-revert.sql. Publish Konnet afterwards (Studio) for the runtime to see it. */
SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;

DECLARE @ProductId int = (SELECT Id FROM dbo.Product WHERE Code = 'KONNET' AND IsDeleted = 0);
IF @ProductId IS NULL THROW 50001, 'No live product with code KONNET', 1;
DECLARE @Now datetimeoffset = SYSDATETIMEOFFSET();
DECLARE @Add int = (SELECT TOP 1 p.Id FROM dbo.FeaturePage p JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId
                    WHERE f.ProductId = @ProductId AND p.Slug = 'field-partners/add' AND p.IsDeleted = 0 ORDER BY p.Id);
IF @Add IS NULL THROW 50002, 'The Add Field Partner page (field-partners/add) is missing', 1;
DECLARE @Personal int = (SELECT TOP 1 Id FROM dbo.PageSection WHERE FeaturePageId = @Add AND PageTitle = 'Personal' AND IsDeleted = 0 ORDER BY Id);
DECLARE @Vehicle  int = (SELECT TOP 1 Id FROM dbo.PageSection WHERE FeaturePageId = @Add AND PageTitle = 'Vehicle' AND IsDeleted = 0 ORDER BY Id);
IF @Personal IS NULL OR @Vehicle IS NULL THROW 50003, 'The Personal or Vehicle section of Add Field Partner is missing', 1;
IF NOT EXISTS (SELECT 1 FROM dbo.PageField WHERE PageSectionId = @Personal AND EntityFieldName = 'ProfilePhoto' AND IsDeleted = 0)
   AND NOT EXISTS (SELECT 1 FROM dbo.PageField fd JOIN dbo.PageSection s ON s.Id = fd.PageSectionId
                   WHERE s.FeaturePageId = @Add AND s.PageTitle = 'Photo' AND fd.EntityFieldName = 'ProfilePhoto' AND fd.IsDeleted = 0 AND s.IsDeleted = 0)
  THROW 50004, 'Run docs/admin-partners/01-konnet-admin-partners.sql first (the profile photo is not in Personal yet)', 1;
IF NOT EXISTS (SELECT 1 FROM dbo.FeaturePage WHERE Id = @Add AND ISJSON(ISNULL(WorkflowJson, N'{}')) = 1)
  THROW 50005, 'The Add Field Partner page has a WorkflowJson that is not valid JSON; not touching it', 1;

SELECT 'BEFORE: Add Field Partner WorkflowJson' AS What, WorkflowJson AS Value FROM dbo.FeaturePage WHERE Id = @Add;

BEGIN TRAN;

/* 1. New sections Address and Photo (copied from Personal for entity name and layout) */
INSERT dbo.PageSection (FeaturePageId, PageTitle, EntityName, Description, DisplayOrder, IsVisible, LayoutTemplate, SaveConfigJson, WorkflowJson, IsPublic, IsActive, IsDeleted, CreatedAt)
SELECT @Add, 'Address', EntityName, NULL, 2, 1, LayoutTemplate, NULL, NULL, 0, 1, 0, @Now
FROM dbo.PageSection WHERE Id = @Personal
  AND NOT EXISTS (SELECT 1 FROM dbo.PageSection WHERE FeaturePageId = @Add AND PageTitle = 'Address' AND IsDeleted = 0);
INSERT dbo.PageSection (FeaturePageId, PageTitle, EntityName, Description, DisplayOrder, IsVisible, LayoutTemplate, SaveConfigJson, WorkflowJson, IsPublic, IsActive, IsDeleted, CreatedAt)
SELECT @Add, 'Photo', EntityName, NULL, 4, 1, LayoutTemplate, NULL, NULL, 0, 1, 0, @Now
FROM dbo.PageSection WHERE Id = @Personal
  AND NOT EXISTS (SELECT 1 FROM dbo.PageSection WHERE FeaturePageId = @Add AND PageTitle = 'Photo' AND IsDeleted = 0);
DECLARE @Address int = (SELECT TOP 1 Id FROM dbo.PageSection WHERE FeaturePageId = @Add AND PageTitle = 'Address' AND IsDeleted = 0 ORDER BY Id);
DECLARE @Photo   int = (SELECT TOP 1 Id FROM dbo.PageSection WHERE FeaturePageId = @Add AND PageTitle = 'Photo' AND IsDeleted = 0 ORDER BY Id);

/* 2. Move the fields (their order and look inside a section are kept) */
UPDATE dbo.PageField SET PageSectionId = @Address, ModifiedAt = @Now
WHERE PageSectionId = @Personal AND IsDeleted = 0 AND EntityFieldName IN ('CurrentAddress', 'City', 'Pincode');
UPDATE dbo.PageField SET PageSectionId = @Photo, ModifiedAt = @Now
WHERE PageSectionId = @Personal AND IsDeleted = 0 AND EntityFieldName = 'ProfilePhoto';

/* 3. Order: Personal 1, Address 2, Vehicle 3, Photo 4; the hidden sections after them */
UPDATE dbo.PageSection SET DisplayOrder = 1, ModifiedAt = @Now WHERE Id = @Personal AND DisplayOrder <> 1;
UPDATE dbo.PageSection SET DisplayOrder = 2, ModifiedAt = @Now WHERE Id = @Address  AND DisplayOrder <> 2;
UPDATE dbo.PageSection SET DisplayOrder = 3, ModifiedAt = @Now WHERE Id = @Vehicle  AND DisplayOrder <> 3;
UPDATE dbo.PageSection SET DisplayOrder = 4, ModifiedAt = @Now WHERE Id = @Photo    AND DisplayOrder <> 4;
UPDATE dbo.PageSection SET DisplayOrder = CASE PageTitle WHEN 'Documents' THEN 5 WHEN 'Bank' THEN 6 ELSE 7 END, ModifiedAt = @Now
WHERE FeaturePageId = @Add AND IsDeleted = 0 AND PageTitle IN ('Documents', 'Bank', 'Emergency contact')
  AND DisplayOrder <> CASE PageTitle WHEN 'Documents' THEN 5 WHEN 'Bank' THEN 6 ELSE 7 END;

/* 4. The page is filled one section at a time (other workflow keys are kept) */
UPDATE dbo.FeaturePage
SET WorkflowJson = JSON_MODIFY(ISNULL(WorkflowJson, N'{}'), '$.form', JSON_QUERY(N'{"steps":true}')), ModifiedAt = @Now
WHERE Id = @Add AND JSON_QUERY(ISNULL(WorkflowJson, N'{}'), '$.form') IS NULL;

COMMIT;

SELECT s.DisplayOrder AS Step, s.PageTitle, s.IsVisible, fd.DisplayOrder, fd.EntityFieldName, fd.IsVisible AS FieldVisible, fd.IsRequired
FROM dbo.PageSection s LEFT JOIN dbo.PageField fd ON fd.PageSectionId = s.Id AND fd.IsDeleted = 0
WHERE s.FeaturePageId = @Add AND s.IsDeleted = 0 ORDER BY s.DisplayOrder, fd.DisplayOrder;

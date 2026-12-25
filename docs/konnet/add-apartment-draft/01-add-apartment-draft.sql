/* Add Apartment starts from GET /api/product/apartments/new (PlatformDB). NOT RUN: review, then run on dev only.
   - "Contact" section loads the draft, so ContactNumber is pre-filled with the signed-in number when the caller has no
     field partner profile (they can still change it).
   - "Basic info" section loads the draft too and gets two read-only fields that show only when the API sends a
     ProfileNotice (a Field Partner with no profile): a Label with the notice and a Link "Finish your profile" to
     onboarding/profile. Their RenderConditionExpression is "Fields.ProfileNotice" (true only when there is text).
   Section WorkflowJson is only written where it is empty (PRINTed otherwise). Idempotent; one transaction.
   Needs the web change that applies render conditions to display fields (dowhatta.web, same change). Publish afterwards. */
SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;

DECLARE @ProductId int = (SELECT Id FROM dbo.Product WHERE Code = 'KONNET' AND IsDeleted = 0);
IF @ProductId IS NULL THROW 50001, 'No live product with code KONNET', 1;
DECLARE @Now datetimeoffset = SYSDATETIMEOFFSET();
DECLARE @PageId int = (SELECT pg.Id FROM dbo.FeaturePage pg JOIN dbo.ProductFeature f ON f.Id = pg.ProductFeatureId
                       WHERE pg.Slug = 'apartments/add' AND pg.IsDeleted = 0 AND f.ProductId = @ProductId AND f.IsDeleted = 0);
IF @PageId IS NULL THROW 50003, 'Page apartments/add is missing', 1;

BEGIN TRAN;

DECLARE @Json nvarchar(max) = N'{"events":{"OnLoad":[{"action":"callApi","url":"/api/product/apartments/new","httpMethod":"GET","bindAs":"object"}]}}';
UPDATE dbo.PageSection SET WorkflowJson = @Json, ModifiedAt = @Now
WHERE FeaturePageId = @PageId AND IsDeleted = 0 AND PageTitle IN ('Basic info', 'Contact') AND NULLIF(LTRIM(WorkflowJson), '') IS NULL;
IF (SELECT COUNT(*) FROM dbo.PageSection WHERE FeaturePageId = @PageId AND IsDeleted = 0 AND PageTitle IN ('Basic info', 'Contact') AND WorkflowJson = @Json) <> 2
  PRINT 'Note: a section had other WorkflowJson (or was not found by title) and was left as it is.';

DECLARE @Basic int = (SELECT TOP 1 Id FROM dbo.PageSection WHERE FeaturePageId = @PageId AND PageTitle = 'Basic info' AND IsDeleted = 0 ORDER BY DisplayOrder, Id);
IF @Basic IS NULL THROW 50004, 'Section "Basic info" of apartments/add is missing', 1;

/* Type ids are PageFieldType: 2 Label, 62 Link. Shown first (DisplayOrder 0), full width, read only. */
IF NOT EXISTS (SELECT 1 FROM dbo.PageField WHERE PageSectionId = @Basic AND EntityFieldName = 'ProfileNotice' AND IsDeleted = 0)
  INSERT dbo.PageField (PageSectionId, FieldName, FieldType, EntityFieldName, Value, DisplayOrder, IsRequired, IsVisible, IsReadOnly, Row, Width, IsActive, IsDeleted, RenderConditionExpression, CreatedAt)
  VALUES (@Basic, 'Profile notice', 2, 'ProfileNotice', NULL, 0, 0, 1, 1, 0, 12, 1, 0, 'Fields.ProfileNotice', @Now);
IF NOT EXISTS (SELECT 1 FROM dbo.PageField WHERE PageSectionId = @Basic AND EntityFieldName = 'FinishProfile' AND IsDeleted = 0)
  INSERT dbo.PageField (PageSectionId, FieldName, FieldType, EntityFieldName, Value, DisplayOrder, IsRequired, IsVisible, IsReadOnly, Row, Width, IsActive, IsDeleted, RenderConditionExpression, CreatedAt)
  VALUES (@Basic, 'Finish your profile', 62, 'FinishProfile', 'onboarding/profile', 0, 0, 1, 1, 0, 12, 1, 0, 'Fields.ProfileNotice', @Now);

COMMIT;

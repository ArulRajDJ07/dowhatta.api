/* ============================================================================================================
   Konnet: "Approve Partners" section on the Admin dashboard (admin/dashboard), for Mobile and Desktop (Portal).
   Drafts only: nothing is published by this script. Safe to run twice (natural keys, one transaction).
   Needs the API from PR 33 (GET api/product/fieldpartner/pending, POST .../{id}/approve and .../reject).

   The section is a list, bound with OnLoad callApi (bindAs list). Each row shows name (or mobile number) and city,
   with two row actions that call the API and then reload the list: Approve (style success) and Reject (style danger,
   asks first). "style" is a new optional key on a row action; a runtime that does not know it shows a plain button.
   ============================================================================================================ */
SET XACT_ABORT ON;

DECLARE @ProductId int = (SELECT Id FROM dbo.Product WHERE Code = 'KONNET' AND IsDeleted = 0);
IF @ProductId IS NULL THROW 50001, 'No live product with code KONNET', 1;
DECLARE @Now datetimeoffset = SYSDATETIMEOFFSET();

DECLARE @FeatureId int = (SELECT Id FROM dbo.ProductFeature WHERE ProductId = @ProductId AND FeatureCode = 'admin-dashboard' AND IsDeleted = 0);
IF @FeatureId IS NULL THROW 50002, 'Feature admin-dashboard not found', 1;
DECLARE @PageId int = (SELECT TOP 1 Id FROM dbo.FeaturePage WHERE ProductFeatureId = @FeatureId AND Slug = 'admin/dashboard' AND IsDeleted = 0);
IF @PageId IS NULL THROW 50003, 'Page admin/dashboard not found', 1;
/* The Tasks list (section 19) is the model for a list section's layout. */
IF NOT EXISTS (SELECT 1 FROM dbo.PageSection WHERE Id = 19 AND IsDeleted = 0) THROW 50004, 'PageSection 19 (model list) not found', 1;

DECLARE @Workflow nvarchar(max) = N'{"events":{"OnLoad":[{"action":"callApi","url":"/api/product/fieldpartner/pending","httpMethod":"GET","bindAs":"list"}]},'
  + N'"rowActions":[{"key":"approve","label":"Approve","style":"success","httpMethod":"POST","url":"/api/product/fieldpartner/{{Row.id}}/approve"},'
  + N'{"key":"reject","label":"Reject","style":"danger","httpMethod":"POST","url":"/api/product/fieldpartner/{{Row.id}}/reject","confirm":"Reject this partner?"}],'
  + N'"list":{"search":true,"emptyText":"No partners waiting for approval"}}';
IF ISJSON(@Workflow) <> 1 THROW 50005, 'Workflow JSON is not valid', 1;

BEGIN TRAN;

IF NOT EXISTS (SELECT 1 FROM dbo.PageSection WHERE FeaturePageId = @PageId AND PageTitle = 'Approve Partners' AND IsDeleted = 0)
  INSERT dbo.PageSection (FeaturePageId, PageTitle, EntityName, DisplayOrder, IsVisible, LayoutTemplate, IsPublic, IsActive, IsDeleted, CreatedAt)
  SELECT @PageId, 'Approve Partners', 'FieldPartner',
         ISNULL((SELECT MIN(DisplayOrder) FROM dbo.PageSection WHERE FeaturePageId = @PageId AND IsDeleted = 0), 1) - 1,
         1, m.LayoutTemplate, 0, 1, 0, @Now
  FROM dbo.PageSection m WHERE m.Id = 19;

DECLARE @SectionId int = (SELECT TOP 1 Id FROM dbo.PageSection WHERE FeaturePageId = @PageId AND PageTitle = 'Approve Partners' AND IsDeleted = 0 ORDER BY Id);

UPDATE dbo.PageSection SET WorkflowJson = @Workflow, ModifiedAt = @Now
WHERE Id = @SectionId AND ISNULL(WorkflowJson, N'') <> @Workflow;

/* Columns: read-only labels named like the properties the pending endpoint returns (PageFieldType 2 = Label). */
DECLARE @cols TABLE (FieldName nvarchar(256), Prop nvarchar(256), Ord int);
INSERT @cols VALUES ('Name','name',1), ('City','city',2), ('Mobile','mobileNumber',3);

INSERT dbo.PageField (PageSectionId, FieldName, FieldType, EntityFieldName, DisplayOrder, IsRequired, IsVisible, IsReadOnly, Row, Width, IsActive, IsDeleted, CreatedAt)
SELECT @SectionId, c.FieldName, 2, c.Prop, c.Ord, 0, 1, 1, c.Ord, 12, 1, 0, @Now
FROM @cols c
WHERE NOT EXISTS (SELECT 1 FROM dbo.PageField x WHERE x.PageSectionId = @SectionId AND x.EntityFieldName = c.Prop AND x.IsDeleted = 0);

COMMIT;

SELECT s.Id AS SectionId, s.PageTitle, s.DisplayOrder, (SELECT COUNT(*) FROM dbo.PageField f WHERE f.PageSectionId = s.Id AND f.IsDeleted = 0) AS Fields
FROM dbo.PageSection s WHERE s.Id = @SectionId;

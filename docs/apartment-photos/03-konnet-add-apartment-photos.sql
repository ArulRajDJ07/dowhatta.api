/* Konnet draft metadata (PlatformDB): State, Total households and Photos on Add Apartment, and the first photo on
   the apartment cards. Needs the Product API with the Apartments State/TotalHouseholds/Photos columns
   (01-AddApartmentPhotosHouseholds.idempotent.sql) and the dowhatta.web multi-file upload and card picture.
   Data only, nothing published, idempotent, one transaction. Not applied anywhere; applying needs Arul's yes.
   - Page "apartments/add", section "Basic info": State after City, Total households after the PIN code (a number
     box, so an empty box stays empty), in that order.
   - A new last step "Photos": one image field that keeps up to 10 .jpg/.png files (validationRulesJson
     {"multiple":true,"maxFiles":10,"accept":".jpg,.png","entity":"Apartments"}).
   - Apartment cards: a read-only Photos value on "apartments / Apartments", "home/field-partner / My apartments",
     "home/apartment-partner / My apartments" and "promote / Available apartments"; the first photo shows on the card.
   - The Apartments entity properties State, TotalHouseholds and Photos (EntityPropertyMetaModel). */
SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;

DECLARE @ProductId int = (SELECT Id FROM dbo.Product WHERE Code = 'KONNET' AND IsDeleted = 0);
IF @ProductId IS NULL THROW 50001, 'No live product with code KONNET', 1;
DECLARE @Page int = (SELECT TOP 1 p.Id FROM dbo.FeaturePage p JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId
                     WHERE f.ProductId = @ProductId AND p.Slug = 'apartments/add' AND p.IsDeleted = 0 ORDER BY p.Id);
IF @Page IS NULL THROW 50002, 'The Add Apartment page is missing', 1;
DECLARE @Basic int = (SELECT TOP 1 s.Id FROM dbo.PageSection s WHERE s.FeaturePageId = @Page AND s.PageTitle = 'Basic info' AND s.IsDeleted = 0 ORDER BY s.Id);
IF @Basic IS NULL THROW 50003, 'The Basic info section of Add Apartment is missing', 1;
DECLARE @Now datetimeoffset = SYSDATETIMEOFFSET();
DECLARE @PhotoRules nvarchar(max) = N'{"multiple":true,"maxFiles":10,"accept":".jpg,.png","entity":"Apartments"}';

BEGIN TRAN;

/* Basic info: State and Total households. */
INSERT dbo.PageField (PageSectionId, FieldName, FieldType, EntityFieldName, DisplayOrder, IsRequired, IsVisible, IsReadOnly, Row, Width, IsActive, IsDeleted, CreatedAt)
SELECT @Basic, v.FieldName, v.FieldType, v.EntityFieldName, 99, 0, 1, 0, 99, 12, 1, 0, @Now
FROM (VALUES ('State', 1, 'State'), ('Total households', 6, 'TotalHouseholds')) v(FieldName, FieldType, EntityFieldName)
WHERE NOT EXISTS (SELECT 1 FROM dbo.PageField x WHERE x.PageSectionId = @Basic AND x.EntityFieldName = v.EntityFieldName AND x.IsDeleted = 0);

/* Order: name, address, city, state, PIN code, total households, then whatever else the section had. */
;WITH ordered AS (
  SELECT fd.Id, ROW_NUMBER() OVER (ORDER BY
           CASE fd.EntityFieldName WHEN 'ApartmentName' THEN 1 WHEN 'Address' THEN 2 WHEN 'City' THEN 3 WHEN 'State' THEN 4
                                   WHEN 'Pincode' THEN 5 WHEN 'TotalHouseholds' THEN 6 ELSE 100 + ISNULL(fd.DisplayOrder, 0) END, fd.Id) AS N
  FROM dbo.PageField fd WHERE fd.PageSectionId = @Basic AND fd.IsDeleted = 0)
UPDATE fd SET fd.DisplayOrder = o.N, fd.Row = o.N, fd.ModifiedAt = @Now
FROM dbo.PageField fd JOIN ordered o ON o.Id = fd.Id WHERE fd.DisplayOrder <> o.N OR ISNULL(fd.Row, 0) <> o.N;

/* Photos: a last step of its own. */
DECLARE @Photos int = (SELECT TOP 1 s.Id FROM dbo.PageSection s WHERE s.FeaturePageId = @Page AND s.PageTitle = 'Photos' AND s.IsDeleted = 0 ORDER BY s.Id);
IF @Photos IS NULL
BEGIN
  INSERT dbo.PageSection (FeaturePageId, PageTitle, EntityName, DisplayOrder, IsVisible, IsPublic, IsActive, IsDeleted, CreatedAt)
  SELECT @Page, 'Photos', 'Apartments', ISNULL(MAX(s.DisplayOrder), 0) + 1, 1, 0, 1, 0, @Now FROM dbo.PageSection s WHERE s.FeaturePageId = @Page AND s.IsDeleted = 0;
  SET @Photos = SCOPE_IDENTITY();
END;
INSERT dbo.PageField (PageSectionId, FieldName, FieldType, EntityFieldName, ValidationRulesJson, DisplayOrder, IsRequired, IsVisible, IsReadOnly, Row, Width, IsActive, IsDeleted, CreatedAt)
SELECT @Photos, 'Photos', 31, 'Photos', @PhotoRules, 1, 0, 1, 0, 1, 12, 1, 0, @Now
WHERE NOT EXISTS (SELECT 1 FROM dbo.PageField x WHERE x.PageSectionId = @Photos AND x.EntityFieldName = 'Photos' AND x.IsDeleted = 0);

/* Cards: the apartment lists get a read-only Photos value; the first photo shows on the card. */
DECLARE @lists TABLE (Slug nvarchar(256), Title nvarchar(256), Id int);
INSERT @lists (Slug, Title, Id)
SELECT v.Slug, v.Title, (SELECT TOP 1 s.Id FROM dbo.PageSection s JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId
                         WHERE f.ProductId = @ProductId AND p.Slug = v.Slug AND s.PageTitle = v.Title AND s.IsDeleted = 0 AND p.IsDeleted = 0 ORDER BY s.Id)
FROM (VALUES ('apartments','Apartments'), ('home/field-partner','My apartments'), ('home/apartment-partner','My apartments'), ('promote','Available apartments')) v(Slug, Title);
IF EXISTS (SELECT 1 FROM @lists WHERE Id IS NULL) THROW 50004, 'An apartment list section is missing', 1;
INSERT dbo.PageField (PageSectionId, FieldName, FieldType, EntityFieldName, DisplayOrder, IsRequired, IsVisible, IsReadOnly, Row, Width, IsActive, IsDeleted, CreatedAt)
SELECT l.Id, 'Photos', 31, 'Photos', 99, 0, 1, 1, 99, 12, 1, 0, @Now FROM @lists l
WHERE NOT EXISTS (SELECT 1 FROM dbo.PageField x WHERE x.PageSectionId = l.Id AND x.EntityFieldName = 'Photos' AND x.IsDeleted = 0);

/* The Apartments entity (ProductDb): the three new properties. */
DECLARE @Entity int = (SELECT TOP 1 Id FROM dbo.EntityMetaModel WHERE ProductId = @ProductId AND EntityName = 'Apartments');
IF @Entity IS NOT NULL
  INSERT dbo.EntityPropertyMetaModel (ProductId, EntityMetaModelId, PropertyName, PropertyType, IsRequired, MaxLength, ForeignKeyEntity, CreatedAt)
  SELECT @ProductId, @Entity, v.PropertyName, v.PropertyType, 0, v.MaxLength, NULL, @Now
  FROM (VALUES ('State', 'string', 100), ('TotalHouseholds', 'int', NULL), ('Photos', 'string', 2000)) v(PropertyName, PropertyType, MaxLength)
  WHERE NOT EXISTS (SELECT 1 FROM dbo.EntityPropertyMetaModel e WHERE e.EntityMetaModelId = @Entity AND e.PropertyName = v.PropertyName);

COMMIT;

SELECT s.PageTitle, s.DisplayOrder AS SectionOrder, fd.DisplayOrder, fd.EntityFieldName, fd.FieldType
FROM dbo.PageSection s JOIN dbo.PageField fd ON fd.PageSectionId = s.Id AND fd.IsDeleted = 0
WHERE s.FeaturePageId = @Page AND s.IsDeleted = 0 ORDER BY s.DisplayOrder, fd.DisplayOrder;

/* Undo (run by hand, Konnet only). Field order in Basic info is not restored; the new fields are removed (marked deleted).
BEGIN TRAN;
DECLARE @U TABLE (Id int);
INSERT @U SELECT fd.Id FROM dbo.PageField fd JOIN dbo.PageSection s ON s.Id = fd.PageSectionId JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId
  JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId JOIN dbo.Product pr ON pr.Id = f.ProductId
WHERE pr.Code = 'KONNET' AND fd.IsDeleted = 0 AND (
      (p.Slug = 'apartments/add' AND fd.EntityFieldName IN ('State', 'TotalHouseholds', 'Photos'))
   OR (fd.EntityFieldName = 'Photos' AND fd.IsReadOnly = 1 AND ((p.Slug = 'apartments' AND s.PageTitle = 'Apartments') OR (p.Slug IN ('home/field-partner', 'home/apartment-partner') AND s.PageTitle = 'My apartments') OR (p.Slug = 'promote' AND s.PageTitle = 'Available apartments'))));
UPDATE dbo.PageField SET IsDeleted = 1, ModifiedAt = SYSDATETIMEOFFSET() WHERE Id IN (SELECT Id FROM @U);
UPDATE s SET s.IsDeleted = 1, s.ModifiedAt = SYSDATETIMEOFFSET() FROM dbo.PageSection s JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId JOIN dbo.Product pr ON pr.Id = f.ProductId
WHERE pr.Code = 'KONNET' AND p.Slug = 'apartments/add' AND s.PageTitle = 'Photos' AND s.IsDeleted = 0;
COMMIT;
*/

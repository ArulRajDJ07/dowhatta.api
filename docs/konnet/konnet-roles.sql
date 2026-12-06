/* Konnet roles and what each may open. Needs migration AddProductRoles.
   Idempotent: roles are matched by RoleKey, and each role's access is replaced with the list below.
   Features are found by name and pages by slug within the KONNET product, so no ids are hardcoded.
   One transaction; it aborts if the product, a feature or a page is missing. Publish Konnet afterwards
   so the runtime sees the roles.
   Equivalent API: POST/PUT api/studio/products/{productId}/roles with the same keys and access. */
SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;

DECLARE @ProductId int = (SELECT Id FROM dbo.Product WHERE Code = 'KONNET' AND IsDeleted = 0);
IF @ProductId IS NULL THROW 50001, 'No live product with code KONNET', 1;

BEGIN TRAN;

DECLARE @roles TABLE (RoleKey nvarchar(100), Name nvarchar(200), Description nvarchar(1000), DisplayOrder int);
INSERT @roles VALUES
 ('Admin',            'Admin',             'Runs the Konnet portal: approvals, field partners, tasks.', 1),
 ('FieldPartner',     'Field Partner',     'Executes tasks and adds apartments.',                       2),
 ('ApartmentPartner', 'Apartment Partner', 'Manages listing availability and bookings.',                3),
 ('BrandPartner',     'Brand Partner',     'Registers a brand, books events and posts promotions.',    4);

/* Access: FeatureName, PageSlug (NULL = whole feature), CanEdit.
   Onboarding & Login has no role: it stays open to every user, as sign-up needs. */
DECLARE @access TABLE (RoleKey nvarchar(100), FeatureName nvarchar(256), PageSlug nvarchar(256) NULL, CanEdit bit);
INSERT @access VALUES
 ('Admin', 'Admin Dashboard',                    NULL, 1),
 ('Admin', 'Field Partner Management',           NULL, 1),
 ('Admin', 'Field Partner Tasks',                NULL, 1),
 ('Admin', 'Apartment Management',               NULL, 1),
 ('Admin', 'Apartment Listings',                 NULL, 0),
 ('Admin', 'Apartment Availability & Bookings',  NULL, 0),
 ('Admin', 'Brand Partner',                      NULL, 0),
 ('Admin', 'Brand Promotion & Booking',          NULL, 0),
 ('FieldPartner', 'Field Partner Tasks',         'tasks', 1),
 ('FieldPartner', 'Apartment Listings',          NULL, 1),
 ('FieldPartner', 'Apartment Management',        NULL, 1),
 ('ApartmentPartner', 'Apartment Availability & Bookings', NULL, 1),
 ('BrandPartner', 'Brand Partner',               NULL, 1),
 ('BrandPartner', 'Brand Promotion & Booking',   NULL, 1);

/* Resolve features and pages; abort on anything missing. */
DECLARE @resolved TABLE (RoleKey nvarchar(100), FeatureId int, PageId int NULL, CanEdit bit);
INSERT @resolved
SELECT a.RoleKey, f.Id, pg.Id, a.CanEdit
FROM @access a
LEFT JOIN dbo.ProductFeature f ON f.ProductId = @ProductId AND f.FeatureName = a.FeatureName AND f.IsDeleted = 0
LEFT JOIN dbo.FeaturePage pg ON a.PageSlug IS NOT NULL AND pg.ProductFeatureId = f.Id AND pg.Slug = a.PageSlug AND pg.IsDeleted = 0;

IF EXISTS (SELECT 1 FROM @resolved WHERE FeatureId IS NULL)
  THROW 50002, 'A Konnet feature named in the access list is missing', 1;
IF EXISTS (SELECT 1 FROM @resolved r JOIN @access a ON a.RoleKey = r.RoleKey AND a.PageSlug IS NOT NULL WHERE r.PageId IS NULL
           AND EXISTS (SELECT 1 FROM dbo.ProductFeature f WHERE f.Id = r.FeatureId AND f.FeatureName = a.FeatureName))
  THROW 50003, 'A Konnet page named in the access list is missing', 1;

/* Roles: insert missing, update the rest. */
UPDATE r SET r.Name = x.Name, r.Description = x.Description, r.DisplayOrder = x.DisplayOrder, r.ModifiedAt = SYSDATETIMEOFFSET()
FROM dbo.ProductRole r JOIN @roles x ON x.RoleKey = r.RoleKey
WHERE r.ProductId = @ProductId AND r.IsDeleted = 0;

INSERT dbo.ProductRole (ProductId, RoleKey, Name, Description, DisplayOrder, IsDeleted, CreatedAt)
SELECT @ProductId, x.RoleKey, x.Name, x.Description, x.DisplayOrder, 0, SYSDATETIMEOFFSET()
FROM @roles x
WHERE NOT EXISTS (SELECT 1 FROM dbo.ProductRole r WHERE r.ProductId = @ProductId AND r.RoleKey = x.RoleKey AND r.IsDeleted = 0);

/* Access: replace for these four roles only. */
DELETE a FROM dbo.ProductRoleAccess a
JOIN dbo.ProductRole r ON r.Id = a.ProductRoleId
WHERE r.ProductId = @ProductId AND r.IsDeleted = 0 AND r.RoleKey IN (SELECT RoleKey FROM @roles);

INSERT dbo.ProductRoleAccess (ProductRoleId, ProductFeatureId, FeaturePageId, CanEdit, CreatedAt)
SELECT r.Id, x.FeatureId, x.PageId, x.CanEdit, SYSDATETIMEOFFSET()
FROM @resolved x
JOIN dbo.ProductRole r ON r.ProductId = @ProductId AND r.RoleKey = x.RoleKey AND r.IsDeleted = 0;

COMMIT;

SELECT r.Id AS RoleId, r.RoleKey, r.Name, COUNT(a.Id) AS AccessRows
FROM dbo.ProductRole r LEFT JOIN dbo.ProductRoleAccess a ON a.ProductRoleId = r.Id
WHERE r.ProductId = @ProductId AND r.IsDeleted = 0
GROUP BY r.Id, r.RoleKey, r.Name, r.DisplayOrder
ORDER BY r.DisplayOrder;

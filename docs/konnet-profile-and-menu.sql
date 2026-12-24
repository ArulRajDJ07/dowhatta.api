/* Konnet draft metadata (PlatformDB): the Field Partner's Profile page, its home tile, and the bottom bar of the deck
   (Dashboard, Tasks, Profile). Data only, no schema change, nothing published. Idempotent, one transaction, with an
   undo block at the end. Needs the web's layoutTemplate 9 (Profile); an older web draws the page as a plain card.

   1. Page "profile" in feature partner-home: one section, layoutTemplate 9, that loads the signed-in partner's own
      record (GET /api/product/fieldpartner/me, its "partner" object). Name, then the details as rows. View only.
   2. FieldPartner may open it (one page of the feature, as for the home).
   3. The home's Profile tile opens it.
   4. Bottom bar for the Field Partner: Home is called Dashboard; My Apartments and Add Apartment leave the bar (still
      on the home's tiles, and still open to the partner); Profile joins it. Map joins once there is a map page. */
SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;

DECLARE @ProductId int = (SELECT Id FROM dbo.Product WHERE Code = 'KONNET' AND IsDeleted = 0);
IF @ProductId IS NULL THROW 50001, 'No live product with code KONNET', 1;
DECLARE @Now datetimeoffset = SYSDATETIMEOFFSET();
DECLARE @FeatureId int = (SELECT Id FROM dbo.ProductFeature WHERE ProductId = @ProductId AND FeatureCode = 'partner-home' AND IsDeleted = 0);
IF @FeatureId IS NULL THROW 50002, 'Feature partner-home not found', 1;
DECLARE @HomeId int = (SELECT Id FROM dbo.FeaturePage WHERE ProductFeatureId = @FeatureId AND Slug = 'home/field-partner' AND IsDeleted = 0);
IF @HomeId IS NULL THROW 50003, 'Page home/field-partner not found', 1;
DECLARE @FieldPartnerRole int = (SELECT Id FROM dbo.ProductRole WHERE ProductId = @ProductId AND RoleKey = 'FieldPartner' AND IsDeleted = 0);
IF @FieldPartnerRole IS NULL THROW 50004, 'Role FieldPartner not found', 1;

BEGIN TRAN;

/* ---------- 1. Profile page ---------- */
IF NOT EXISTS (SELECT 1 FROM dbo.FeaturePage WHERE ProductFeatureId = @FeatureId AND Slug = 'profile' AND IsDeleted = 0)
  INSERT dbo.FeaturePage (ProductFeatureId, Slug, PageTitle, Description, EntityName, DisplayOrder, IsVisible, IsPublic, ShowInMenu,
                          RequiresApproval, IsEditableInStage, IsActive, IsDeleted, CreatedAt)
  VALUES (@FeatureId, 'profile', 'Profile', 'The signed-in partner''s own details', 'FieldPartner', 20, 1, 0, 0, 0, 0, 1, 0, @Now);
DECLARE @ProfileId int = (SELECT Id FROM dbo.FeaturePage WHERE ProductFeatureId = @FeatureId AND Slug = 'profile' AND IsDeleted = 0);

IF NOT EXISTS (SELECT 1 FROM dbo.PageSection WHERE FeaturePageId = @ProfileId AND PageTitle = 'My profile' AND IsDeleted = 0)
  INSERT dbo.PageSection (FeaturePageId, PageTitle, Description, EntityName, DisplayOrder, LayoutTemplate, IsVisible, IsPublic, IsActive, IsDeleted, CreatedAt, WorkflowJson)
  VALUES (@ProfileId, 'My profile', 'Field Partner', 'FieldPartner', 1, 9, 1, 0, 1, 0, @Now,
          N'{"events":{"OnLoad":[{"action":"callApi","url":"/api/product/fieldpartner/me","httpMethod":"GET","resultPath":"partner","bindAs":"object"}]}}');
DECLARE @SectionId int = (SELECT Id FROM dbo.PageSection WHERE FeaturePageId = @ProfileId AND PageTitle = 'My profile' AND IsDeleted = 0);

/* Field type 2 is Label (read-only text). The first one is the name under the picture; the rest are rows. */
DECLARE @f TABLE (EntityFieldName nvarchar(256), FieldName nvarchar(256), DisplayOrder int);
INSERT @f VALUES ('FullName','Name',1), ('MobileNumber','Mobile',2), ('EmailAddress','Email',3), ('City','City',4),
                 ('VehicleType','Vehicle',5), ('VehicleNumber','Vehicle number',6), ('ApprovalStatus','Status',7);
INSERT dbo.PageField (PageSectionId, FieldName, FieldType, EntityFieldName, DisplayOrder, IsRequired, IsVisible, IsReadOnly, Row, Width, IsActive, IsDeleted, CreatedAt)
SELECT @SectionId, f.FieldName, 2, f.EntityFieldName, f.DisplayOrder, 0, 1, 1, f.DisplayOrder, 12, 1, 0, @Now
FROM @f f
WHERE NOT EXISTS (SELECT 1 FROM dbo.PageField x WHERE x.PageSectionId = @SectionId AND x.EntityFieldName = f.EntityFieldName AND x.IsDeleted = 0);

/* ---------- 2. Access (view) ---------- */
IF NOT EXISTS (SELECT 1 FROM dbo.ProductRoleAccess WHERE ProductRoleId = @FieldPartnerRole AND ProductFeatureId = @FeatureId
               AND (FeaturePageId IS NULL OR FeaturePageId = 0 OR FeaturePageId = @ProfileId))
  INSERT dbo.ProductRoleAccess (ProductRoleId, ProductFeatureId, FeaturePageId, CanEdit, CreatedAt)
  VALUES (@FieldPartnerRole, @FeatureId, @ProfileId, 0, @Now);

/* ---------- 3. The home's Profile tile ---------- */
UPDATE fd SET fd.Value = N'profile', fd.ModifiedAt = @Now
FROM dbo.PageField fd JOIN dbo.PageSection s ON s.Id = fd.PageSectionId
WHERE s.FeaturePageId = @HomeId AND s.PageTitle = N'Quick actions' AND s.IsDeleted = 0 AND fd.IsDeleted = 0
  AND fd.FieldName = N'Profile' AND ISNULL(fd.Value, N'') <> N'profile';

/* ---------- 4. Bottom bar (mobile, Field Partner group) ---------- */
DECLARE @Group int = (SELECT TOP 1 ParentId FROM dbo.ProductNavigation WHERE ProductId = @ProductId AND Route = 'home/field-partner' AND IsDeleted = 0);
IF @Group IS NULL THROW 50005, 'Field Partner menu (Home item) not found', 1;
UPDATE dbo.ProductNavigation SET Name = N'Dashboard', DisplayOrder = 0, ModifiedAt = @Now
WHERE ProductId = @ProductId AND ParentId = @Group AND Route = 'home/field-partner' AND IsDeleted = 0 AND Name <> N'Dashboard';
UPDATE dbo.ProductNavigation SET IsVisible = 0, ModifiedAt = @Now
WHERE ProductId = @ProductId AND ParentId = @Group AND Route IN ('apartments','apartments/add') AND IsDeleted = 0 AND IsVisible = 1;
IF NOT EXISTS (SELECT 1 FROM dbo.ProductNavigation WHERE ProductId = @ProductId AND ParentId = @Group AND Route = 'profile' AND IsDeleted = 0)
  INSERT dbo.ProductNavigation (ProductId, Platform, ParentId, NavigationType, NavigationGroup, Name, Icon, Route, DisplayOrder, IsVisible, IsActive,
                                ProductFeatureId, FeaturePageId, CreatedAt, IsDeleted)
  SELECT @ProductId, h.Platform, @Group, h.NavigationType, h.NavigationGroup, N'Profile', N'user', 'profile', 9, 1, 1, @FeatureId, @ProfileId, @Now, 0
  FROM dbo.ProductNavigation h WHERE h.ProductId = @ProductId AND h.ParentId = @Group AND h.Route = 'home/field-partner' AND h.IsDeleted = 0;

COMMIT;

SELECT n.DisplayOrder, n.Name, n.Route, n.IsVisible FROM dbo.ProductNavigation n
WHERE n.ProductId = @ProductId AND n.ParentId = @Group AND n.IsDeleted = 0 ORDER BY n.IsVisible DESC, n.DisplayOrder;

/* ---------- Undo (run by hand) ----------
BEGIN TRAN;
DECLARE @P int = (SELECT p.Id FROM dbo.FeaturePage p JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId JOIN dbo.Product pr ON pr.Id = f.ProductId
                  WHERE pr.Code = 'KONNET' AND f.FeatureCode = 'partner-home' AND p.Slug = 'profile' AND p.IsDeleted = 0);
DECLARE @G int = (SELECT TOP 1 n.ParentId FROM dbo.ProductNavigation n JOIN dbo.Product pr ON pr.Id = n.ProductId WHERE pr.Code = 'KONNET' AND n.Route = 'home/field-partner' AND n.IsDeleted = 0);
UPDATE dbo.ProductNavigation SET IsDeleted = 1 WHERE ParentId = @G AND Route = 'profile';
UPDATE dbo.ProductNavigation SET IsVisible = 1 WHERE ParentId = @G AND Route IN ('apartments','apartments/add');
UPDATE dbo.ProductNavigation SET Name = N'Home' WHERE ParentId = @G AND Route = 'home/field-partner';
UPDATE fd SET fd.Value = NULL FROM dbo.PageField fd JOIN dbo.PageSection s ON s.Id = fd.PageSectionId JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId
WHERE p.Slug = 'home/field-partner' AND s.PageTitle = N'Quick actions' AND fd.FieldName = N'Profile';
DELETE dbo.ProductRoleAccess WHERE FeaturePageId = @P;
UPDATE dbo.PageField SET IsDeleted = 1 WHERE PageSectionId IN (SELECT Id FROM dbo.PageSection WHERE FeaturePageId = @P);
UPDATE dbo.PageSection SET IsDeleted = 1 WHERE FeaturePageId = @P;
UPDATE dbo.FeaturePage SET IsDeleted = 1 WHERE Id = @P;
COMMIT;
*/

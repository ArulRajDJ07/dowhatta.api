/* READ ONLY. Konnet menus by role: what the live PlatformDB holds now. Nothing is changed; no personal data is returned. */
SET NOCOUNT ON;
DECLARE @P int = (SELECT Id FROM dbo.Product WHERE Code = 'KONNET' AND IsDeleted = 0);

/* 1. Published snapshots (latest first) and which is active */
SELECT TOP 5 Id, Version, IsActive, PublishedAt FROM dbo.ApplicationContextSnapshot WHERE ProductId = @P ORDER BY Id DESC;

/* 2. Menu rows: category > menu, per platform */
SELECT n.Id, n.Platform, n.ParentId, g.Name AS ParentName, n.NavigationType, n.Name, n.Icon, n.Route, n.DisplayOrder, n.IsVisible, n.IsActive,
       n.ProductFeatureId, f.FeatureCode, n.FeaturePageId, p.Slug
FROM dbo.ProductNavigation n
LEFT JOIN dbo.ProductNavigation g ON g.Id = n.ParentId
LEFT JOIN dbo.ProductFeature f ON f.Id = n.ProductFeatureId
LEFT JOIN dbo.FeaturePage p ON p.Id = n.FeaturePageId
WHERE n.ProductId = @P AND n.IsDeleted = 0
ORDER BY n.Platform, ISNULL(n.ParentId, n.Id), n.NavigationType, n.DisplayOrder, n.Id;

/* 3. Role access: whole-feature rows have FeaturePageId NULL/0. (menus-by-role.sql NOT applied = Admin still has whole-feature rows for
      availability, brand-promotion, partner-tasks, brand-partner, apartment-listings.) */
SELECT r.RoleKey, f.FeatureCode, a.FeaturePageId, p.Slug, a.CanEdit
FROM dbo.ProductRoleAccess a
JOIN dbo.ProductRole r ON r.Id = a.ProductRoleId AND r.ProductId = @P AND r.IsDeleted = 0
JOIN dbo.ProductFeature f ON f.Id = a.ProductFeatureId
LEFT JOIN dbo.FeaturePage p ON p.Id = a.FeaturePageId
ORDER BY r.RoleKey, f.FeatureCode, p.Slug;

/* 4. Pages that exist (slug, feature, title) */
SELECT f.FeatureCode, p.Slug, p.PageTitle, p.IsVisible, p.ShowInMenu FROM dbo.FeaturePage p JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId
WHERE f.ProductId = @P AND p.IsDeleted = 0 AND f.IsDeleted = 0 ORDER BY f.FeatureCode, p.DisplayOrder, p.Slug;

/* 5. Role of the sign-in in Arul's screenshot: ROLE NAME ONLY. Replace @Mobile with Arul's own number for this one run;
      do not paste the number into any reply, file or PR. */
DECLARE @Mobile bigint = NULL;  -- <- Arul's number, run-time only
SELECT r.RoleKey AS RoleOfThatSignIn FROM dbo.UserDetail u JOIN dbo.ProductRole r ON r.Id = u.RoleId WHERE u.PhoneNumber = @Mobile;

/* 6. Does the name have a home? columns of the tables that hold a person's details (names only) */
SELECT TABLE_NAME, COLUMN_NAME FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME IN ('UserDetail') ORDER BY ORDINAL_POSITION;

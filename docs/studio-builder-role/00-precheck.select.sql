/* READ-ONLY. Run against PlatformDB before 01-studio-builder-role.sql. Changes nothing, prints no passwords.
   Answers: 1. which product is Studio and which organization owns it; 2. who could be a builder;
   3. is each user in the same organization as the products they would edit (the drafts and Studio API check the
   product's organization against the token's org_id; a mismatch answers 404). */
SET NOCOUNT ON;

PRINT '1. Products and the organization that owns each (Studio is code DESIGNPROD)';
SELECT p.Id AS ProductId, p.Code, p.Name, p.OrganizationID, p.IsDeleted
FROM dbo.Product p ORDER BY p.OrganizationID, p.Id;

PRINT '2. Roles on the Studio product (the StudioBuilder role is created by the script if it is missing)';
SELECT r.Id AS RoleId, r.RoleKey, r.Name, r.IsDeleted
FROM dbo.ProductRole r JOIN dbo.Product p ON p.Id = r.ProductId
WHERE p.Code = 'DESIGNPROD' ORDER BY r.DisplayOrder;

PRINT '3. Active users, their organization and current role (candidates for builders are the people who sign in to Studio)';
SELECT u.Id AS UserId, u.UserName, u.OrganizationID, u.RoleId, r.RoleKey AS CurrentRoleKey, rp.Code AS RoleProduct, u.IsActive
FROM dbo.UserDetail u
LEFT JOIN dbo.ProductRole r ON r.Id = u.RoleId
LEFT JOIN dbo.Product rp ON rp.Id = r.ProductId
WHERE u.IsActive = 1 ORDER BY u.OrganizationID, u.UserName;

PRINT '4. Per user: products in their own organization vs in other organizations (other-organization products answer 404 on drafts)';
SELECT u.UserName, u.OrganizationID AS UserOrganization,
       SUM(CASE WHEN p.OrganizationID = u.OrganizationID THEN 1 ELSE 0 END) AS ProductsInOwnOrganization,
       SUM(CASE WHEN p.OrganizationID <> u.OrganizationID THEN 1 ELSE 0 END) AS ProductsInOtherOrganizations,
       STRING_AGG(CASE WHEN p.OrganizationID <> u.OrganizationID THEN p.Code END, ', ') AS OtherOrganizationProducts
FROM dbo.UserDetail u CROSS JOIN dbo.Product p
WHERE u.IsActive = 1 AND p.IsDeleted = 0
GROUP BY u.UserName, u.OrganizationID ORDER BY u.OrganizationID, u.UserName;

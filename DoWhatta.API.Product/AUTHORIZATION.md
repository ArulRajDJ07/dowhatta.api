# DoWhatta Product API – Authorization (Runtime)

This project implements **Product-scoped authorization** without touching Platform DB tables.

## Core rule

- **Platform** owns identity (UserDetails, invitations, etc.)
- **Product** owns authorization (who can do what inside this product)

Product APIs validate:
1. User is authenticated (JWT)
2. User is **active** for `(PlatformUserId, OrganizationId, ProductId)`
3. Optional: the user has a required **permission**

## How to secure endpoints

### Require authentication only

```csharp
[Authorize]
public class FieldPartnerController : ControllerBase { ... }
```

### Require a permission

Use either of the supported policy formats:

```csharp
[Authorize(Policy = "PERM:Konnet.EntityMaster.Read")]
// or
[Authorize(Policy = "Konnet.EntityMaster.Read")]
```

Permission policies are created dynamically by `ProductAuthorizationPolicyProvider`.

## Claims and product context

The handler resolves runtime context using `Runtime` settings in `appsettings.json`:

- `Runtime:UserIdClaimType` (default `sub`)
- `Runtime:OrganizationIdClaimType` (default `org_id`)
- `Runtime:DeploymentProductId` (if >0, the product id is fixed per deployment)

If `DeploymentProductId` is 0, it will try `productId` / `product` / `pid` claims.

## Product DB tables

- `ProductUserAuthorization`
- `ProductUserRole`
- `ProductUserPermission`

Seed example (SQL Server):

```sql
INSERT INTO ProductUserAuthorization (PlatformUserId, OrganizationId, ProductId, IsActive, CreatedAt)
VALUES ('<sub>', 1, 1001, 1, SYSUTCDATETIME());

DECLARE @AuthId INT = SCOPE_IDENTITY();

INSERT INTO ProductUserRole (ProductUserAuthorizationId, RoleCode, CreatedAt)
VALUES (@AuthId, 'KONNET_ADMIN', SYSUTCDATETIME());

INSERT INTO ProductUserPermission (ProductUserAuthorizationId, PermissionCode, IsGranted, CreatedAt)
VALUES (@AuthId, 'Konnet.EntityMaster.Read', 1, SYSUTCDATETIME());
```

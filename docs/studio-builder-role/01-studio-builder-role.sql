/* WHEN TO USE THIS SCRIPT: only for logins that are dedicated to building (they do not also use an app as, say, a Konnet Admin) AND
   only where the Studio product (code DESIGNPROD) exists. A user has ONE role, so this REPLACES the current role.
   For a login that must keep its app role (e.g. the Konnet Admin who also builds), or on an environment with no DESIGNPROD (dev),
   do NOT use this script: list the user id in the API setting Studio:BuilderUserIds instead (no database change). Both ways can be mixed.

   Gives the StudioBuilder role to the people who build products in Studio. RUN THIS BEFORE THE NEW API CODE GOES LIVE:
   once the code is live, Studio and the Studio API (publish, pins, metadata, users, drafts) answer 403 to anyone without the role.
   PlatformDB. Idempotent. One transaction. Undo: 02-studio-builder-role-revert.sql.

   1. Fill in the user names below (UserDetail.UserName; for OTP users that is the phone number).
   2. Run 00-precheck.select.sql first and check the organization column.
   3. A user has ONE role (UserDetail.RoleId): this REPLACES the user's current role, so use a login that builds
      products, not one that also uses an app as a partner. The previous RoleId is saved in dbo.StudioBuilderRoleBackup for the undo.
      The user must sign in again (or refresh the token) to get the role in the token.
   Creates ProductRole 'StudioBuilder' on the Studio product (code DESIGNPROD) if missing. Aborts without changes if the
   product or a user is missing or inactive, or if no user is named. */
SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;

DECLARE @builders TABLE (UserName nvarchar(256) PRIMARY KEY);
INSERT @builders VALUES (N'<<replace with a Studio login user name>>');   -- add one row per builder

IF EXISTS (SELECT 1 FROM @builders WHERE UserName LIKE N'<<%') THROW 50001, 'Fill in the builder user names first.', 1;
DECLARE @StudioId int = (SELECT Id FROM dbo.Product WHERE Code = 'DESIGNPROD' AND IsDeleted = 0);
IF @StudioId IS NULL THROW 50002, 'No live product with code DESIGNPROD (Studio). Nothing changed. Use the API setting Studio:BuilderUserIds instead (see README).', 1;
IF EXISTS (SELECT 1 FROM @builders b WHERE NOT EXISTS (SELECT 1 FROM dbo.UserDetail u WHERE u.UserName = b.UserName AND u.IsActive = 1))
    THROW 50003, 'A named user does not exist or is not active.', 1;

BEGIN TRAN;

IF NOT EXISTS (SELECT 1 FROM dbo.ProductRole WHERE ProductId = @StudioId AND RoleKey = 'StudioBuilder' AND IsDeleted = 0)
    INSERT dbo.ProductRole (ProductId, RoleKey, Name, Description, DisplayOrder, IsDeleted, CreatedAt)
    VALUES (@StudioId, 'StudioBuilder', 'Studio Builder', 'Builds products in Studio: metadata, publishing, snapshot pins, users and drafts.', 1, 0, SYSDATETIMEOFFSET());
DECLARE @RoleId int = (SELECT Id FROM dbo.ProductRole WHERE ProductId = @StudioId AND RoleKey = 'StudioBuilder' AND IsDeleted = 0);

IF OBJECT_ID('dbo.StudioBuilderRoleBackup') IS NULL
    CREATE TABLE dbo.StudioBuilderRoleBackup (UserId int NOT NULL PRIMARY KEY, PreviousRoleId int NOT NULL, ChangedAt datetimeoffset NOT NULL);

-- Remember each user's previous role once (a rerun must not overwrite it with the builder role).
INSERT dbo.StudioBuilderRoleBackup (UserId, PreviousRoleId, ChangedAt)
SELECT u.Id, u.RoleId, SYSDATETIMEOFFSET()
FROM dbo.UserDetail u JOIN @builders b ON b.UserName = u.UserName
WHERE u.IsActive = 1 AND u.RoleId <> @RoleId
  AND NOT EXISTS (SELECT 1 FROM dbo.StudioBuilderRoleBackup k WHERE k.UserId = u.Id);

UPDATE u SET u.RoleId = @RoleId, u.ModifiedAt = SYSDATETIMEOFFSET()
FROM dbo.UserDetail u JOIN @builders b ON b.UserName = u.UserName WHERE u.IsActive = 1;

IF NOT EXISTS (SELECT 1 FROM dbo.UserDetail WHERE RoleId = @RoleId AND IsActive = 1) THROW 50004, 'No active builder would remain: nothing changed.', 1;
COMMIT;

SELECT u.Id AS UserId, u.UserName, u.OrganizationID, k.PreviousRoleId, u.RoleId AS NewRoleId
FROM dbo.UserDetail u JOIN @builders b ON b.UserName = u.UserName LEFT JOIN dbo.StudioBuilderRoleBackup k ON k.UserId = u.Id;

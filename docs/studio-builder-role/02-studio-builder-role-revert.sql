/* Undo of 01-studio-builder-role.sql. PlatformDB. Gives every user changed by 01 the role they had before,
   then removes the StudioBuilder role if nobody has it, and drops the backup table.
   Undoing the SCRIPT does not undo the CODE: while the new API is live, nobody can reach Studio without the role.
   To let everyone signed in use Studio again, set Studio:AllowAnySignedInUser=true (emergency switch) or roll the API back. */
SET XACT_ABORT ON;
SET NOCOUNT ON;
IF OBJECT_ID('dbo.StudioBuilderRoleBackup') IS NULL THROW 50010, 'Nothing to undo: dbo.StudioBuilderRoleBackup does not exist.', 1;

BEGIN TRAN;
DECLARE @StudioId int = (SELECT Id FROM dbo.Product WHERE Code = 'DESIGNPROD');
DECLARE @RoleId int = (SELECT Id FROM dbo.ProductRole WHERE ProductId = @StudioId AND RoleKey = 'StudioBuilder' AND IsDeleted = 0);

UPDATE u SET u.RoleId = k.PreviousRoleId, u.ModifiedAt = SYSDATETIMEOFFSET()
FROM dbo.UserDetail u JOIN dbo.StudioBuilderRoleBackup k ON k.UserId = u.Id
WHERE u.RoleId = @RoleId;                       -- only users still on the builder role

DELETE FROM dbo.StudioBuilderRoleBackup;
DROP TABLE dbo.StudioBuilderRoleBackup;

IF @RoleId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.UserDetail WHERE RoleId = @RoleId)
    UPDATE dbo.ProductRole SET IsDeleted = 1, ModifiedAt = SYSDATETIMEOFFSET() WHERE Id = @RoleId;
COMMIT;

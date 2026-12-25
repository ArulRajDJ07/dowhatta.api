/* Revert for the Admin profile photo (run by hand, only if it is backed out). DESTROYS the AdminProfile table (every Admin photo). Remove the page/menu setting that calls PUT api/product/profile/me/photo first. Idempotent. */
﻿BEGIN TRANSACTION;
IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225121546_AddAdminProfile'
)
BEGIN
    DROP TABLE [AdminProfile];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225121546_AddAdminProfile'
)
BEGIN
    DELETE FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225121546_AddAdminProfile';
END;

COMMIT;
GO


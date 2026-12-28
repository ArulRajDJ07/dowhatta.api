/* Revert for the saved name (run by hand, only if it is backed out). DESTROYS the saved names (AdminProfile.DisplayName); photos stay. Idempotent. */
BEGIN TRANSACTION;
IF EXISTS (SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261228022359_AddProfileDisplayName')
BEGIN
    ALTER TABLE [AdminProfile] DROP COLUMN [DisplayName];
    DELETE FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261228022359_AddProfileDisplayName';
END;
COMMIT;
GO

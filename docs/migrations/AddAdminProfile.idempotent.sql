/* Adds the AdminProfile table (Admin profile photo). Not applied by CI or the app; run by hand once approved. Undo: RevertAddAdminProfile.sql. Idempotent. */
﻿BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225121546_AddAdminProfile'
)
BEGIN
    CREATE TABLE [AdminProfile] (
        [Id] int NOT NULL IDENTITY,
        [OrganizationId] int NOT NULL,
        [MobileKey] nvarchar(10) NOT NULL,
        [ProfilePhoto] nvarchar(500) NULL,
        [CreatedAt] datetimeoffset NULL,
        [ModifiedAt] datetimeoffset NULL,
        [ModifiedBy] int NULL,
        CONSTRAINT [PK_AdminProfile] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225121546_AddAdminProfile'
)
BEGIN
    CREATE UNIQUE INDEX [IX_AdminProfile_OrganizationId_MobileKey] ON [AdminProfile] ([OrganizationId], [MobileKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225121546_AddAdminProfile'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261225121546_AddAdminProfile', N'10.0.10');
END;

COMMIT;
GO


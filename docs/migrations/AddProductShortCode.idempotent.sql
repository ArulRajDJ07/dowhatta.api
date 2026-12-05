-- Platform context (DoWhattaDBContext): add Product.ShortCode.
-- Safe to run more than once. Run against the Platform database only.
--
-- Platform migrations now live in DoWhatta.API.Platform/Migrations (baseline copied from the old DoWhatta.API).
-- Step 1 records that baseline as applied when its tables already exist, so a later Database.Migrate()
-- on the Platform API never tries to re-create existing tables.
BEGIN TRANSACTION;

IF OBJECT_ID(N'[__EFMigrationsHistory]', N'U') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;

IF OBJECT_ID(N'[Product]', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20260126214132_Baselines_ApplicationContextSnapshot')
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20260126214132_Baselines_ApplicationContextSnapshot', N'10.0.10');
END;

IF COL_LENGTH(N'[Product]', N'ShortCode') IS NULL
BEGIN
    ALTER TABLE [Product] ADD [ShortCode] nvarchar(10) NULL;
END;

IF NOT EXISTS (SELECT 1 FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261205192916_AddProductShortCode')
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261205192916_AddProductShortCode', N'10.0.10');
END;

COMMIT;
GO

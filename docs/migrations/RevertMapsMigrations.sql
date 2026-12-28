/* Revert for PR 42 (run by hand, only if the maps work is backed out). Undoes AddApartmentPosition, then AddFieldPartnerLocation.
   DESTROYS the FieldPartnerLocation table (consents and last positions) and every apartment latitude / longitude.
   Run docs/konnet-maps-live.sql undo and docs/konnet-maps.sql undo first, so no page still reads them. Idempotent. */
﻿BEGIN TRANSACTION;
IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224142723_AddApartmentPosition'
)
BEGIN
    DECLARE @var nvarchar(max);
    SELECT @var = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Apartments]') AND [c].[name] = N'Latitude');
    IF @var IS NOT NULL EXEC(N'ALTER TABLE [Apartments] DROP CONSTRAINT ' + @var + ';');
    ALTER TABLE [Apartments] DROP COLUMN [Latitude];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224142723_AddApartmentPosition'
)
BEGIN
    DECLARE @var1 nvarchar(max);
    SELECT @var1 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Apartments]') AND [c].[name] = N'Longitude');
    IF @var1 IS NOT NULL EXEC(N'ALTER TABLE [Apartments] DROP CONSTRAINT ' + @var1 + ';');
    ALTER TABLE [Apartments] DROP COLUMN [Longitude];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224142723_AddApartmentPosition'
)
BEGIN
    DELETE FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224142723_AddApartmentPosition';
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224142600_AddFieldPartnerLocation'
)
BEGIN
    DROP TABLE [FieldPartnerLocation];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224142600_AddFieldPartnerLocation'
)
BEGIN
    DELETE FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224142600_AddFieldPartnerLocation';
END;

COMMIT;
GO


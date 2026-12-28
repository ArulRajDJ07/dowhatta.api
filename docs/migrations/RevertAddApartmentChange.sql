-- Reverts AddApartmentChange: drops the apartment change trail.
BEGIN TRANSACTION;
IF EXISTS (SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261228135701_AddApartmentChange')
BEGIN
    DROP TABLE [ApartmentChange];
    DELETE FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261228135701_AddApartmentChange';
END;
COMMIT;
GO

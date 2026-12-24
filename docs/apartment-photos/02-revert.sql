-- Product database. Drops the three columns (their data is lost); other apartment data is untouched.
IF EXISTS (SELECT 1 FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261224142134_AddApartmentPhotosHouseholds')
BEGIN
    ALTER TABLE [Apartments] DROP COLUMN [Photos];
    ALTER TABLE [Apartments] DROP COLUMN [State];
    ALTER TABLE [Apartments] DROP COLUMN [TotalHouseholds];
    DELETE FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261224142134_AddApartmentPhotosHouseholds';
END;
GO

-- Product database. Idempotent. NOT applied anywhere; applying needs Arul's yes.
-- Adds three nullable columns to Apartments. Existing rows and screens are unaffected.
IF NOT EXISTS (SELECT 1 FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261224142134_AddApartmentPhotosHouseholds')
BEGIN
    ALTER TABLE [Apartments] ADD [Photos] nvarchar(2000) NULL;
    ALTER TABLE [Apartments] ADD [State] nvarchar(100) NULL;
    ALTER TABLE [Apartments] ADD [TotalHouseholds] int NULL;
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion]) VALUES (N'20261224142134_AddApartmentPhotosHouseholds', N'10.0.10');
END;
GO

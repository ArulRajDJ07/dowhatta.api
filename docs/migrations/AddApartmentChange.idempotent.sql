BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228135701_AddApartmentChange'
)
BEGIN
    CREATE TABLE [ApartmentChange] (
        [Id] int NOT NULL IDENTITY,
        [OrganizationId] int NOT NULL,
        [ApartmentId] int NOT NULL,
        [ApartmentName] nvarchar(200) NOT NULL,
        [Kind] nvarchar(20) NOT NULL,
        [ChangedByMobile] nvarchar(10) NULL,
        [ChangedByName] nvarchar(200) NULL,
        [ChangedByRole] nvarchar(30) NOT NULL,
        [ChangedAt] datetimeoffset NOT NULL,
        [FieldsJson] nvarchar(max) NOT NULL,
        [ReviewedAt] datetimeoffset NULL,
        [ReviewedByMobile] nvarchar(10) NULL,
        [CreatedAt] datetimeoffset NULL,
        [ModifiedAt] datetimeoffset NULL,
        [ModifiedBy] int NULL,
        CONSTRAINT [PK_ApartmentChange] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228135701_AddApartmentChange'
)
BEGIN
    CREATE INDEX [IX_ApartmentChange_ApartmentId] ON [ApartmentChange] ([ApartmentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228135701_AddApartmentChange'
)
BEGIN
    CREATE INDEX [IX_ApartmentChange_OrganizationId_ReviewedAt_ChangedAt] ON [ApartmentChange] ([OrganizationId], [ReviewedAt], [ChangedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228135701_AddApartmentChange'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261228135701_AddApartmentChange', N'10.0.10');
END;

COMMIT;
GO


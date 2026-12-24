BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224142600_AddFieldPartnerLocation'
)
BEGIN
    CREATE TABLE [FieldPartnerLocation] (
        [Id] int NOT NULL IDENTITY,
        [OrganizationId] int NOT NULL,
        [FieldPartnerId] int NOT NULL,
        [ConsentedAt] datetime2 NOT NULL,
        [Latitude] decimal(9,6) NULL,
        [Longitude] decimal(9,6) NULL,
        [AccuracyMeters] decimal(8,1) NULL,
        [RecordedAt] datetime2 NULL,
        [CreatedAt] datetimeoffset NULL,
        [ModifiedAt] datetimeoffset NULL,
        [ModifiedBy] int NULL,
        CONSTRAINT [PK_FieldPartnerLocation] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224142600_AddFieldPartnerLocation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_FieldPartnerLocation_OrganizationId_FieldPartnerId] ON [FieldPartnerLocation] ([OrganizationId], [FieldPartnerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224142600_AddFieldPartnerLocation'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261224142600_AddFieldPartnerLocation', N'10.0.10');
END;

COMMIT;
GO


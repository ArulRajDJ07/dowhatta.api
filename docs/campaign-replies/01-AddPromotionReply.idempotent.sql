-- Product database. Idempotent. NOT applied anywhere; applying needs Arul's yes. Adds the PromotionReply table (campaign replies).
BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224142312_AddPromotionReply'
)
BEGIN
    CREATE TABLE [PromotionReply] (
        [Id] int NOT NULL IDENTITY,
        [OrganizationId] int NOT NULL,
        [PromotionPostId] int NOT NULL,
        [ApartmentId] int NOT NULL,
        [AuthorRole] nvarchar(50) NOT NULL,
        [Decision] nvarchar(50) NOT NULL,
        [Message] nvarchar(1000) NULL,
        [CreatedAt] datetimeoffset NULL,
        [ModifiedAt] datetimeoffset NULL,
        [ModifiedBy] int NULL,
        CONSTRAINT [PK_PromotionReply] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224142312_AddPromotionReply'
)
BEGIN
    CREATE INDEX [IX_PromotionReply_OrganizationId] ON [PromotionReply] ([OrganizationId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224142312_AddPromotionReply'
)
BEGIN
    CREATE INDEX [IX_PromotionReply_OrganizationId_PromotionPostId_ApartmentId] ON [PromotionReply] ([OrganizationId], [PromotionPostId], [ApartmentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224142312_AddPromotionReply'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261224142312_AddPromotionReply', N'10.0.10');
END;

COMMIT;
GO


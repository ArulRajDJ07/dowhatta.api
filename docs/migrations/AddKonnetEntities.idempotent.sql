BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205143851_AddKonnetEntities'
)
BEGIN

    IF OBJECT_ID(N'[ApplicationContextSnapshot]', N'U') IS NULL
    BEGIN
        CREATE TABLE [ApplicationContextSnapshot] (
            [Id] int NOT NULL IDENTITY,
            [ProductId] int NOT NULL,
            [Version] int NOT NULL,
            [IsActive] bit NOT NULL,
            [PublishedAt] datetimeoffset NOT NULL,
            [PayloadJson] nvarchar(max) NOT NULL,
            [CreatedAt] datetimeoffset NULL,
            [ModifiedAt] datetimeoffset NULL,
            [ModifiedBy] int NULL,
            CONSTRAINT [PK_ApplicationContextSnapshot] PRIMARY KEY ([Id])
        );
        CREATE INDEX [IX_ApplicationContextSnapshot_ProductId_IsActive] ON [ApplicationContextSnapshot] ([ProductId], [IsActive]);
        CREATE UNIQUE INDEX [IX_ApplicationContextSnapshot_ProductId_Version] ON [ApplicationContextSnapshot] ([ProductId], [Version]);
    END
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205143851_AddKonnetEntities'
)
BEGIN
    CREATE TABLE [ApartmentAvailability] (
        [Id] int NOT NULL IDENTITY,
        [OrganizationId] int NOT NULL,
        [ApartmentId] int NOT NULL,
        [IsListingEnabled] bit NOT NULL,
        [EnableEntireWeek] bit NOT NULL,
        [AvailableDays] nvarchar(100) NULL,
        [StartTime] time NULL,
        [EndTime] time NULL,
        [EnableForMonth] bit NOT NULL,
        [ValidFrom] datetime2 NULL,
        [ValidTo] datetime2 NULL,
        [IsSuspended] bit NOT NULL,
        [CreatedAt] datetimeoffset NULL,
        [ModifiedAt] datetimeoffset NULL,
        [ModifiedBy] int NULL,
        CONSTRAINT [PK_ApartmentAvailability] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205143851_AddKonnetEntities'
)
BEGIN
    CREATE TABLE [Booking] (
        [Id] int NOT NULL IDENTITY,
        [OrganizationId] int NOT NULL,
        [BrandId] int NOT NULL,
        [ApartmentId] int NOT NULL,
        [EventId] int NOT NULL,
        [BookingDate] datetime2 NOT NULL,
        [TimeSlot] nvarchar(50) NOT NULL,
        [Amount] decimal(18,2) NOT NULL,
        [CampaignNotes] nvarchar(1000) NULL,
        [Status] nvarchar(50) NOT NULL,
        [CreatedAt] datetimeoffset NULL,
        [ModifiedAt] datetimeoffset NULL,
        [ModifiedBy] int NULL,
        CONSTRAINT [PK_Booking] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205143851_AddKonnetEntities'
)
BEGIN
    CREATE TABLE [Brand] (
        [Id] int NOT NULL IDENTITY,
        [OrganizationId] int NOT NULL,
        [BrandName] nvarchar(256) NOT NULL,
        [Industry] nvarchar(100) NOT NULL,
        [Website] nvarchar(256) NULL,
        [ContactName] nvarchar(256) NOT NULL,
        [Email] nvarchar(256) NOT NULL,
        [Phone] nvarchar(20) NOT NULL,
        [Status] nvarchar(50) NULL,
        [CreatedAt] datetimeoffset NULL,
        [ModifiedAt] datetimeoffset NULL,
        [ModifiedBy] int NULL,
        CONSTRAINT [PK_Brand] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205143851_AddKonnetEntities'
)
BEGIN
    CREATE TABLE [PartnerTask] (
        [Id] int NOT NULL IDENTITY,
        [OrganizationId] int NOT NULL,
        [FieldPartnerId] int NOT NULL,
        [ApartmentId] int NULL,
        [Title] nvarchar(256) NOT NULL,
        [TaskType] nvarchar(50) NOT NULL,
        [Location] nvarchar(256) NULL,
        [Address] nvarchar(500) NULL,
        [Latitude] decimal(9,6) NULL,
        [Longitude] decimal(9,6) NULL,
        [ScheduledDate] datetime2 NOT NULL,
        [StartTime] time NULL,
        [EndTime] time NULL,
        [Status] nvarchar(50) NOT NULL,
        [Notes] nvarchar(1000) NULL,
        [CreatedAt] datetimeoffset NULL,
        [ModifiedAt] datetimeoffset NULL,
        [ModifiedBy] int NULL,
        CONSTRAINT [PK_PartnerTask] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205143851_AddKonnetEntities'
)
BEGIN
    CREATE TABLE [ProductUserAuthorization] (
        [Id] int NOT NULL IDENTITY,
        [PlatformUserId] nvarchar(200) NOT NULL,
        [OrganizationId] bigint NOT NULL,
        [ProductId] bigint NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAt] datetimeoffset NULL,
        [ModifiedAt] datetimeoffset NULL,
        [ModifiedBy] int NULL,
        CONSTRAINT [PK_ProductUserAuthorization] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205143851_AddKonnetEntities'
)
BEGIN
    CREATE TABLE [PromotionPost] (
        [Id] int NOT NULL IDENTITY,
        [OrganizationId] int NOT NULL,
        [BrandId] int NOT NULL,
        [Title] nvarchar(256) NOT NULL,
        [Description] nvarchar(1000) NOT NULL,
        [TargetLocation] nvarchar(256) NULL,
        [VenueTypes] nvarchar(200) NULL,
        [BudgetMin] decimal(18,2) NULL,
        [BudgetMax] decimal(18,2) NULL,
        [OfferToApartment] nvarchar(1000) NULL,
        [StartDate] datetime2 NULL,
        [EndDate] datetime2 NULL,
        [Status] nvarchar(50) NOT NULL,
        [CreatedAt] datetimeoffset NULL,
        [ModifiedAt] datetimeoffset NULL,
        [ModifiedBy] int NULL,
        CONSTRAINT [PK_PromotionPost] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205143851_AddKonnetEntities'
)
BEGIN
    CREATE TABLE [ProductUserPermission] (
        [Id] int NOT NULL IDENTITY,
        [ProductUserAuthorizationId] int NOT NULL,
        [PermissionCode] nvarchar(200) NOT NULL,
        [IsGranted] bit NOT NULL,
        [CreatedAt] datetimeoffset NULL,
        [ModifiedAt] datetimeoffset NULL,
        [ModifiedBy] int NULL,
        CONSTRAINT [PK_ProductUserPermission] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ProductUserPermission_ProductUserAuthorization_ProductUserAuthorizationId] FOREIGN KEY ([ProductUserAuthorizationId]) REFERENCES [ProductUserAuthorization] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205143851_AddKonnetEntities'
)
BEGIN
    CREATE TABLE [ProductUserRole] (
        [Id] int NOT NULL IDENTITY,
        [ProductUserAuthorizationId] int NOT NULL,
        [RoleCode] nvarchar(100) NOT NULL,
        [CreatedAt] datetimeoffset NULL,
        [ModifiedAt] datetimeoffset NULL,
        [ModifiedBy] int NULL,
        CONSTRAINT [PK_ProductUserRole] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ProductUserRole_ProductUserAuthorization_ProductUserAuthorizationId] FOREIGN KEY ([ProductUserAuthorizationId]) REFERENCES [ProductUserAuthorization] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205143851_AddKonnetEntities'
)
BEGIN
    CREATE INDEX [IX_ApartmentAvailability_OrganizationId] ON [ApartmentAvailability] ([OrganizationId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205143851_AddKonnetEntities'
)
BEGIN
    CREATE INDEX [IX_ApartmentAvailability_OrganizationId_ApartmentId] ON [ApartmentAvailability] ([OrganizationId], [ApartmentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205143851_AddKonnetEntities'
)
BEGIN
    CREATE INDEX [IX_Booking_OrganizationId] ON [Booking] ([OrganizationId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205143851_AddKonnetEntities'
)
BEGIN
    CREATE INDEX [IX_Booking_OrganizationId_ApartmentId] ON [Booking] ([OrganizationId], [ApartmentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205143851_AddKonnetEntities'
)
BEGIN
    CREATE INDEX [IX_Booking_OrganizationId_BrandId] ON [Booking] ([OrganizationId], [BrandId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205143851_AddKonnetEntities'
)
BEGIN
    CREATE INDEX [IX_Booking_OrganizationId_EventId] ON [Booking] ([OrganizationId], [EventId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205143851_AddKonnetEntities'
)
BEGIN
    CREATE INDEX [IX_Brand_OrganizationId] ON [Brand] ([OrganizationId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205143851_AddKonnetEntities'
)
BEGIN
    CREATE INDEX [IX_PartnerTask_OrganizationId] ON [PartnerTask] ([OrganizationId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205143851_AddKonnetEntities'
)
BEGIN
    CREATE INDEX [IX_PartnerTask_OrganizationId_ApartmentId] ON [PartnerTask] ([OrganizationId], [ApartmentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205143851_AddKonnetEntities'
)
BEGIN
    CREATE INDEX [IX_PartnerTask_OrganizationId_FieldPartnerId] ON [PartnerTask] ([OrganizationId], [FieldPartnerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205143851_AddKonnetEntities'
)
BEGIN
    CREATE UNIQUE INDEX [UX_ProductUserAuthorization_UserOrgProduct] ON [ProductUserAuthorization] ([PlatformUserId], [OrganizationId], [ProductId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205143851_AddKonnetEntities'
)
BEGIN
    CREATE UNIQUE INDEX [UX_ProductUserPermission_UserPermission] ON [ProductUserPermission] ([ProductUserAuthorizationId], [PermissionCode]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205143851_AddKonnetEntities'
)
BEGIN
    CREATE UNIQUE INDEX [UX_ProductUserRole_UserRole] ON [ProductUserRole] ([ProductUserAuthorizationId], [RoleCode]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205143851_AddKonnetEntities'
)
BEGIN
    CREATE INDEX [IX_PromotionPost_OrganizationId] ON [PromotionPost] ([OrganizationId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205143851_AddKonnetEntities'
)
BEGIN
    CREATE INDEX [IX_PromotionPost_OrganizationId_BrandId] ON [PromotionPost] ([OrganizationId], [BrandId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205143851_AddKonnetEntities'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261205143851_AddKonnetEntities', N'10.0.10');
END;

COMMIT;
GO


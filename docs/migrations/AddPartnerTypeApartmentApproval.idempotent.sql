BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228135651_AddPartnerTypeApartmentApproval'
)
BEGIN
    ALTER TABLE [FieldPartner] ADD [PartnerType] nvarchar(20) NOT NULL DEFAULT N'Standard';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228135651_AddPartnerTypeApartmentApproval'
)
BEGIN
    ALTER TABLE [Apartments] ADD [ApprovalStatus] nvarchar(20) NOT NULL DEFAULT N'Approved';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228135651_AddPartnerTypeApartmentApproval'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261228135651_AddPartnerTypeApartmentApproval', N'10.0.10');
END;

COMMIT;
GO


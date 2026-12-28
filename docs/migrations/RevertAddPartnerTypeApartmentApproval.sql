-- Reverts AddPartnerTypeApartmentApproval: drops FieldPartner.PartnerType and Apartments.ApprovalStatus.
BEGIN TRANSACTION;
IF EXISTS (SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261228135651_AddPartnerTypeApartmentApproval')
BEGIN
    DECLARE @df1 nvarchar(256) = (SELECT d.name FROM sys.default_constraints d JOIN sys.columns c ON c.default_object_id = d.object_id WHERE d.parent_object_id = OBJECT_ID(N'[FieldPartner]') AND c.name = N'PartnerType');
    IF @df1 IS NOT NULL EXEC(N'ALTER TABLE [FieldPartner] DROP CONSTRAINT [' + @df1 + N']');
    ALTER TABLE [FieldPartner] DROP COLUMN [PartnerType];
    DECLARE @df2 nvarchar(256) = (SELECT d.name FROM sys.default_constraints d JOIN sys.columns c ON c.default_object_id = d.object_id WHERE d.parent_object_id = OBJECT_ID(N'[Apartments]') AND c.name = N'ApprovalStatus');
    IF @df2 IS NOT NULL EXEC(N'ALTER TABLE [Apartments] DROP CONSTRAINT [' + @df2 + N']');
    ALTER TABLE [Apartments] DROP COLUMN [ApprovalStatus];
    DELETE FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261228135651_AddPartnerTypeApartmentApproval';
END;
COMMIT;
GO

-- Product database. Removes the PromotionReply table and its migration record. Drops every reply: run only to undo 01.
IF EXISTS (SELECT 1 FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261224142312_AddPromotionReply')
BEGIN
    DROP TABLE IF EXISTS [PromotionReply];
    DELETE FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261224142312_AddPromotionReply';
END;
GO

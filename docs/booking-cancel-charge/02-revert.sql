-- Product database. Removes the column and its recorded charges (the bookings stay). Run after rolling the API back.
IF EXISTS (SELECT 1 FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261225030253_AddBookingCancellationCharge')
BEGIN
    ALTER TABLE [Booking] DROP CONSTRAINT [DF_Booking_CancellationCharge];
    ALTER TABLE [Booking] DROP COLUMN [CancellationCharge];
    DELETE FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261225030253_AddBookingCancellationCharge';
END;
GO

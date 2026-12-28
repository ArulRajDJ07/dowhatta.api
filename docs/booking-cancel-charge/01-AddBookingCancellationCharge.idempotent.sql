-- Product database. Idempotent. NOT applied anywhere; applying needs Arul's yes.
-- Adds Booking.CancellationCharge (decimal(18,2), NOT NULL, default 0): the late-cancellation charge recorded when a brand
-- cancels. Existing bookings get 0. Run this BEFORE deploying the API that includes the column, or booking queries fail.
IF NOT EXISTS (SELECT 1 FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261225030253_AddBookingCancellationCharge')
BEGIN
    ALTER TABLE [Booking] ADD [CancellationCharge] decimal(18,2) NOT NULL CONSTRAINT [DF_Booking_CancellationCharge] DEFAULT 0.0;

    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion]) VALUES (N'20261225030253_AddBookingCancellationCharge', N'10.0.10');
END;
GO

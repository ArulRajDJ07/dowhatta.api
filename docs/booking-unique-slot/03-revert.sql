-- Product database. Removes the index; bookings are untouched.
-- Filtered indexes need QUOTED_IDENTIFIER ON; sqlcmd defaults it to OFF, so set it explicitly.
SET QUOTED_IDENTIFIER ON;
GO

IF EXISTS (SELECT 1 FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261224141340_AddBookingUniqueLiveSlot')
BEGIN
    DROP INDEX [UX_Booking_LiveSlot] ON [Booking];
    DELETE FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261224141340_AddBookingUniqueLiveSlot';
END;
GO

-- Product database. Removes the index; bookings are untouched.
IF EXISTS (SELECT 1 FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261224141340_AddBookingUniqueLiveSlot')
BEGIN
    DROP INDEX [UX_Booking_LiveSlot] ON [Booking];
    DELETE FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261224141340_AddBookingUniqueLiveSlot';
END;
GO

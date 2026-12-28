-- Product database. Idempotent. NOT applied anywhere; applying needs Arul's yes.
-- Aborts with no change if live duplicate bookings exist (run 01-find-duplicate-bookings.select.sql first).
-- Filtered indexes need QUOTED_IDENTIFIER ON; sqlcmd defaults it to OFF, so set it explicitly.
SET QUOTED_IDENTIFIER ON;
GO

IF NOT EXISTS (SELECT 1 FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261224141340_AddBookingUniqueLiveSlot')
BEGIN
    IF EXISTS (SELECT 1 FROM dbo.Booking WHERE Status <> N'Cancelled'
               GROUP BY OrganizationId, ApartmentId, BookingDate, TimeSlot HAVING COUNT(*) > 1)
        THROW 50001, 'Live duplicate bookings exist (same organization, apartment, date and slot). Resolve them, then run again. Nothing was changed.', 1;

    CREATE UNIQUE INDEX [UX_Booking_LiveSlot] ON [Booking] ([OrganizationId], [ApartmentId], [BookingDate], [TimeSlot]) WHERE [Status] <> 'Cancelled';

    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion]) VALUES (N'20261224141340_AddBookingUniqueLiveSlot', N'10.0.10');
END;
GO

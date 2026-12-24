-- READ ONLY. Run against the Product database before applying the index.
-- Lists live (non-cancelled) bookings that share organization, apartment, calendar date and slot.
-- Any row here would make CREATE UNIQUE INDEX fail. Cancel or fix all but one of each group first.
SELECT b.OrganizationId, b.ApartmentId, CAST(b.BookingDate AS date) AS BookingDay, LTRIM(RTRIM(b.TimeSlot)) AS TimeSlot,
       COUNT(*) AS Bookings, STRING_AGG(CONCAT(b.Id, ' (', b.Status, ')'), ', ') AS BookingIds
FROM dbo.Booking b
WHERE b.Status <> N'Cancelled'
GROUP BY b.OrganizationId, b.ApartmentId, CAST(b.BookingDate AS date), LTRIM(RTRIM(b.TimeSlot))
HAVING COUNT(*) > 1
ORDER BY BookingDay, b.ApartmentId;

-- The index itself is exact on BookingDate (date AND time) and TimeSlot as stored. The API now saves BookingDate as
-- midnight and a trimmed slot, so only older rows can differ by time of day or spaces. This second query finds the
-- exact clashes the index would reject (and is the one that must return no rows):
SELECT b.OrganizationId, b.ApartmentId, b.BookingDate, b.TimeSlot, COUNT(*) AS Bookings, STRING_AGG(CAST(b.Id AS varchar(20)), ', ') AS BookingIds
FROM dbo.Booking b
WHERE b.Status <> N'Cancelled'
GROUP BY b.OrganizationId, b.ApartmentId, b.BookingDate, b.TimeSlot
HAVING COUNT(*) > 1;

/* Undo 01-konnet-seed-events.sql: soft-deletes the starter events that no booking uses. Nothing is removed. */
SET XACT_ABORT ON;
SET NOCOUNT ON;
UPDATE ev SET ev.IsDeleted = 1, ev.ModifiedAt = SYSDATETIMEOFFSET()
FROM dbo.[Event] ev
WHERE ev.OrganizationId = 1 AND ev.Description = N'Konnet starter event' AND ev.IsDeleted = 0
  AND NOT EXISTS (SELECT 1 FROM dbo.Booking b WHERE b.EventId = ev.Id);

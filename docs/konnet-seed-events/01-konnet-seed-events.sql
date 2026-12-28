/* Konnet starter data (the database that holds the Product tables): the Event list a brand picks from on "Booking Details".
   Nothing in the repo created Events, and the app has no screen to add one, so on a clean database the Event box reads
   "No options" and a brand cannot book (browser test, local copy, 28 Dec 2026; test report #27).
   The names are the six event types the Add Apartment form offers ("Supported event types"), so a brand can pick what
   an apartment hosts. Organization 1, like the rest of Konnet's data. Data only, no schema change.
   Idempotent: a name that already exists in the organization is not added again; a starter row that the undo script
   soft-deleted is switched back on. Nothing is deleted.
   Undo: 02-konnet-seed-events-revert.sql (soft-deletes only these rows, and only those with no booking). */
SET XACT_ABORT ON;
SET NOCOUNT ON;
DECLARE @Org int = 1;
DECLARE @Now datetimeoffset = SYSDATETIMEOFFSET();
DECLARE @e TABLE (EventName nvarchar(256), Category nvarchar(256), Description nvarchar(max));
INSERT @e VALUES
 (N'Product Sampling',   N'Promotion', N'Konnet starter event'),
 (N'Stall / Booth',      N'Promotion', N'Konnet starter event'),
 (N'Banner Display',     N'Promotion', N'Konnet starter event'),
 (N'Flyer Distribution', N'Promotion', N'Konnet starter event'),
 (N'Weekend Event',      N'Community', N'Konnet starter event'),
 (N'Festival Event',     N'Community', N'Konnet starter event');
BEGIN TRAN;
INSERT dbo.[Event] (OrganizationId, EventName, Category, Description, IsDeleted, CreatedAt)
SELECT @Org, e.EventName, e.Category, e.Description, 0, @Now FROM @e e
WHERE NOT EXISTS (SELECT 1 FROM dbo.[Event] x WHERE x.OrganizationId = @Org AND x.EventName = e.EventName);
PRINT CONCAT('events added: ', @@ROWCOUNT);
UPDATE dbo.[Event] SET IsDeleted = 0, ModifiedAt = @Now WHERE OrganizationId = @Org AND Description = N'Konnet starter event' AND IsDeleted = 1;
PRINT CONCAT('starter events switched back on: ', @@ROWCOUNT);
COMMIT;
SELECT Id, EventName, Category, IsDeleted FROM dbo.[Event] WHERE OrganizationId = @Org ORDER BY Id;

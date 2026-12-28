/* Konnet draft metadata (PlatformDB): #23, #24 and #26 of the 26 Dec 2026 test. Data only, no schema change, draft rows
   only: nothing is published. Idempotent. One transaction. NOT run on dev (paused until 1 Jan). Undo: 04-...revert.sql.
   Needs the Product API with GET apartmentavailability/for/{apartmentId} and the web with OnFieldChange_<field> steps
   (both in the PRs of this thread).

   1. Page "availability" (Enable Listings), page WorkflowJson "events" gets two entries (others are kept):
      OnFieldChange_ApartmentId     picking an apartment loads its saved listing into the form (#23)
      OnFieldChange_EnableEntireWeek  the switch ticks all seven days, and clears them when turned off (#24)
   2. Admin dashboard, section "Partner counts": the tile "Apartment partners" (ApartmentPartnerCount, which counts
      distinct contact numbers of apartments, not partners) becomes "Apartments" and shows ApartmentCount, so the label
      says what is counted. A real partner count needs the Platform user list (not available to the Product API). */
SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
DECLARE @ProductId int = (SELECT Id FROM dbo.Product WHERE Code = 'KONNET' AND IsDeleted = 0);
IF @ProductId IS NULL THROW 50001, 'No live product with code KONNET', 1;
DECLARE @Now datetimeoffset = SYSDATETIMEOFFSET();
DECLARE @Page int = (SELECT TOP 1 p.Id FROM dbo.FeaturePage p JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId
                     WHERE f.ProductId = @ProductId AND f.IsDeleted = 0 AND p.IsDeleted = 0 AND p.Slug = 'availability' ORDER BY p.Id);
IF @Page IS NULL THROW 50002, 'Page availability is missing', 1;

DECLARE @ApartmentSteps nvarchar(max) = N'[{"action":"callApi","url":"/api/product/apartmentavailability/for/{{Fields.ApartmentId}}","httpMethod":"GET"}]';
DECLARE @WeekSteps nvarchar(max) = N'[{"action":"setValue","field":"AvailableDays","value":"Mon,Tue,Wed,Thu,Fri,Sat,Sun","when":"{{Fields.EnableEntireWeek}} == true"},{"action":"setValue","field":"AvailableDays","value":"","when":"{{Fields.EnableEntireWeek}} == false"}]';

BEGIN TRAN;

DECLARE @Flow nvarchar(max) = (SELECT WorkflowJson FROM dbo.FeaturePage WHERE Id = @Page);
IF NULLIF(LTRIM(@Flow), N'') IS NULL SET @Flow = N'{}';
IF ISJSON(@Flow) <> 1 THROW 50003, 'availability has a WorkflowJson that is not JSON; fix it by hand first', 1;
DECLARE @New nvarchar(max) = @Flow;
/* JSON_MODIFY cannot add "events"."X" under an events object that is not there, and then silently changes nothing (the script printed 0 and the page kept '{}'). Create "events" first. */
IF JSON_QUERY(@New, '$.events') IS NULL SET @New = JSON_MODIFY(@New, '$.events', JSON_QUERY(N'{}'));
IF JSON_QUERY(@New, '$.events."OnFieldChange_ApartmentId"') IS NULL
    SET @New = JSON_MODIFY(@New, '$.events."OnFieldChange_ApartmentId"', JSON_QUERY(@ApartmentSteps));
IF JSON_QUERY(@New, '$.events."OnFieldChange_EnableEntireWeek"') IS NULL
    SET @New = JSON_MODIFY(@New, '$.events."OnFieldChange_EnableEntireWeek"', JSON_QUERY(@WeekSteps));
UPDATE dbo.FeaturePage SET WorkflowJson = @New, ModifiedAt = @Now WHERE Id = @Page AND ISNULL(WorkflowJson, N'') <> @New;
PRINT CONCAT('1. availability workflow changed: ', @@ROWCOUNT);

UPDATE fd SET fd.FieldName = N'Apartments', fd.EntityFieldName = 'ApartmentCount', fd.ModifiedAt = @Now
FROM dbo.PageField fd
JOIN dbo.PageSection s ON s.Id = fd.PageSectionId AND s.IsDeleted = 0 AND s.PageTitle = 'Partner counts'
JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId AND p.IsDeleted = 0 AND p.Slug = 'admin/dashboard'
JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId AND f.ProductId = @ProductId AND f.IsDeleted = 0
WHERE fd.IsDeleted = 0 AND fd.EntityFieldName = 'ApartmentPartnerCount'
  AND NOT EXISTS (SELECT 1 FROM dbo.PageField x WHERE x.PageSectionId = s.Id AND x.EntityFieldName = 'ApartmentCount' AND x.IsDeleted = 0);
PRINT CONCAT('2. dashboard tile renamed to Apartments: ', @@ROWCOUNT);

COMMIT;
SELECT WorkflowJson FROM dbo.FeaturePage WHERE Id = @Page;

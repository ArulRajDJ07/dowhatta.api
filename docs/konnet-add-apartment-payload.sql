/* Konnet draft metadata (PlatformDB): Add Apartment sends the new fields it shows.
   The page's save config lists what it sends (payloadMap), and State, Total households and Photos (apartment-photos/03)
   and the location pin (konnet-maps-live.sql, "Position") were added to the page but not to that list, so an apartment
   was saved without them. This adds each key that is missing; the keys already there are not touched.
   Data only, nothing published, idempotent, one transaction, undo at the end (run by hand). */
SET XACT_ABORT ON;
SET NOCOUNT ON;
DECLARE @Now datetimeoffset = SYSDATETIMEOFFSET();
DECLARE @ProductId int = (SELECT Id FROM dbo.Product WHERE Code = 'KONNET' AND IsDeleted = 0);
IF @ProductId IS NULL THROW 50001, 'No live product with code KONNET', 1;
DECLARE @Page int = (SELECT TOP 1 p.Id FROM dbo.FeaturePage p JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId
                     WHERE f.ProductId = @ProductId AND p.Slug = 'apartments/add' AND p.IsDeleted = 0 ORDER BY p.Id);
IF @Page IS NULL THROW 50002, 'The Add Apartment page is missing', 1;
DECLARE @Save nvarchar(max) = (SELECT SaveConfigJson FROM dbo.FeaturePage WHERE Id = @Page);
IF ISJSON(@Save) <> 1 OR JSON_QUERY(@Save, '$.payloadMap') IS NULL THROW 50003, 'Add Apartment has no payloadMap to add to', 1;

SELECT 'before' AS [When], @Save AS SaveConfigJson;

/* Each key goes in only when the page has the field (so running it before the photos or map scripts adds nothing for them). */
DECLARE @Keys TABLE (K nvarchar(50));
INSERT @Keys VALUES ('State'), ('TotalHouseholds'), ('Photos'), ('Position');
DECLARE @K nvarchar(50);
DECLARE c CURSOR LOCAL FAST_FORWARD FOR
  SELECT k.K FROM @Keys k
  WHERE JSON_VALUE(@Save, '$.payloadMap."' + k.K + '"') IS NULL
    AND EXISTS (SELECT 1 FROM dbo.PageField fd JOIN dbo.PageSection s ON s.Id = fd.PageSectionId
                WHERE s.FeaturePageId = @Page AND s.IsDeleted = 0 AND fd.IsDeleted = 0 AND fd.EntityFieldName = k.K);
OPEN c;
FETCH NEXT FROM c INTO @K;
WHILE @@FETCH_STATUS = 0
BEGIN
  SET @Save = JSON_MODIFY(@Save, '$.payloadMap."' + @K + '"', @K);
  FETCH NEXT FROM c INTO @K;
END;
CLOSE c; DEALLOCATE c;

BEGIN TRAN;
UPDATE dbo.FeaturePage SET SaveConfigJson = @Save, ModifiedAt = @Now WHERE Id = @Page AND ISNULL(SaveConfigJson, N'') <> @Save;
COMMIT;

SELECT 'after' AS [When], SaveConfigJson FROM dbo.FeaturePage WHERE Id = @Page;
GO

/* ---------- Undo (run by hand) ----------
SET XACT_ABORT ON;
DECLARE @Page int = (SELECT TOP 1 p.Id FROM dbo.FeaturePage p JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId JOIN dbo.Product pr ON pr.Id = f.ProductId
                     WHERE pr.Code = 'KONNET' AND p.Slug = 'apartments/add' AND p.IsDeleted = 0 ORDER BY p.Id);
DECLARE @Save nvarchar(max) = (SELECT SaveConfigJson FROM dbo.FeaturePage WHERE Id = @Page);
SET @Save = JSON_MODIFY(JSON_MODIFY(JSON_MODIFY(JSON_MODIFY(@Save, '$.payloadMap.State', NULL), '$.payloadMap.TotalHouseholds', NULL), '$.payloadMap.Photos', NULL), '$.payloadMap.Position', NULL);
UPDATE dbo.FeaturePage SET SaveConfigJson = @Save, ModifiedAt = SYSDATETIMEOFFSET() WHERE Id = @Page;
*/

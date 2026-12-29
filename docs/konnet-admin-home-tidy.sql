/* Konnet draft metadata (PlatformDB): tidy the Admin home on a phone. Data only (no schema), draft rows, idempotent, one transaction, NOT run anywhere.
   Needs the dowhatta.web change that defines the two layout classes (they are generic Higgs options, any product can use them):
     higgs-rows-compact   each card of the section is one slim row: icon, title, status badge, arrow at the right.
     higgs-tiles-fill-last  an odd last tile takes the whole row instead of sitting beside an empty space.
   1. "Needs your attention" (admin/dashboard): + higgs-rows-compact.
   2. "Partners" tiles (admin/dashboard): + higgs-tiles-fill-last, so "Apartment changes" is not alone beside a gap. (Its colour and picture come from the
      web CSS by the tile's icon, like the other tiles.)
   3. "Partners" tiles also get konnet-text-sm (Konnet's theme class): one step smaller text on this page only (greeting, tiles, headings, rows).
   Only these two Admin sections change; the Field, Apartment and Brand homes and every other list are not touched.
   Publish Konnet afterwards. Undo: the commented block at the end. */
SET XACT_ABORT ON;
SET NOCOUNT ON;
DECLARE @Now datetimeoffset = SYSDATETIMEOFFSET();
BEGIN TRAN;

DECLARE @Changed TABLE (Title nvarchar(100), Cls nvarchar(60));
DECLARE @Want TABLE (N int IDENTITY(1,1), Title nvarchar(100), Cls nvarchar(60));
INSERT @Want (Title, Cls) VALUES (N'Needs your attention', N'higgs-rows-compact'), (N'Partners', N'higgs-tiles-fill-last'), (N'Partners', N'konnet-text-sm');
DECLARE @i int = 1;
WHILE @i <= (SELECT COUNT(*) FROM @Want)
BEGIN
    UPDATE s SET s.WorkflowJson = JSON_MODIFY(s.WorkflowJson, '$.section.cssClass', JSON_VALUE(s.WorkflowJson, '$.section.cssClass') + N' ' + w.Cls), s.ModifiedAt = @Now
    OUTPUT inserted.PageTitle, w.Cls INTO @Changed
    FROM dbo.PageSection s
    JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId
    JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId
    JOIN dbo.Product pr ON pr.Id = f.ProductId
    JOIN @Want w ON w.Title = s.PageTitle AND w.N = @i
    WHERE pr.Code = 'KONNET' AND p.Slug = 'admin/dashboard' AND s.IsDeleted = 0 AND s.LayoutTemplate IN (7, 8)
      AND ISJSON(s.WorkflowJson) = 1 AND JSON_VALUE(s.WorkflowJson, '$.section.cssClass') IS NOT NULL
      AND (N' ' + JSON_VALUE(s.WorkflowJson, '$.section.cssClass') + N' ') NOT LIKE N'% ' + w.Cls + N' %';
    SET @i += 1;
END;

COMMIT;
SELECT (SELECT COUNT(*) FROM @Changed) AS SectionsChanged /* 3 the first time, 0 the second */;
SELECT s.PageTitle, s.LayoutTemplate, JSON_VALUE(s.WorkflowJson, '$.section.cssClass') AS CssClass
FROM dbo.PageSection s JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId JOIN dbo.Product pr ON pr.Id = f.ProductId
WHERE pr.Code = 'KONNET' AND p.Slug = 'admin/dashboard' AND s.IsDeleted = 0 AND s.PageTitle IN (N'Needs your attention', N'Partners') ORDER BY s.DisplayOrder;
/* Undo: UPDATE s SET s.WorkflowJson = JSON_MODIFY(s.WorkflowJson, '$.section.cssClass', LTRIM(REPLACE(REPLACE(REPLACE(N' ' + JSON_VALUE(s.WorkflowJson, '$.section.cssClass'), N' higgs-rows-compact', N''), N' higgs-tiles-fill-last', N''), N' konnet-text-sm', N'')))
   FROM dbo.PageSection s JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId WHERE p.Slug = 'admin/dashboard' AND s.IsDeleted = 0 AND s.PageTitle IN (N'Needs your attention', N'Partners') AND ISJSON(s.WorkflowJson) = 1; */

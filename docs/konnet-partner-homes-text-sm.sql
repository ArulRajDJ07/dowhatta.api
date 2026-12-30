/* Konnet draft metadata (PlatformDB): one step smaller text on the Field Partner, Apartment Partner and Brand Partner homes, like the Admin home
   (konnet-admin-home-tidy.sql). Data only, no schema, draft rows, idempotent, one transaction, NOT run anywhere. No web deploy needed: the
   "konnet-text-sm" class and its CSS are already in dowhatta.web main (PR 118). The class goes on each home's "Summary" tiles section; the CSS then
   applies to that whole page (greeting, headings, tiles, cards, badges), and only to pages that carry the class.
   Publish Konnet afterwards. Expect SectionsChanged = 3 the first time and 0 the second. Undo: the commented block at the end. */
SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
DECLARE @Now datetimeoffset = SYSDATETIMEOFFSET();
BEGIN TRAN;

DECLARE @Changed TABLE (Slug nvarchar(256));
UPDATE s SET s.WorkflowJson = JSON_MODIFY(s.WorkflowJson, '$.section.cssClass', JSON_VALUE(s.WorkflowJson, '$.section.cssClass') + N' konnet-text-sm'), s.ModifiedAt = @Now
OUTPUT p.Slug INTO @Changed
FROM dbo.PageSection s
JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId
JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId
JOIN dbo.Product pr ON pr.Id = f.ProductId
WHERE pr.Code = 'KONNET' AND p.Slug IN ('home/field-partner', 'home/apartment-partner', 'brand/dashboard') AND p.IsDeleted = 0
  AND s.PageTitle = N'Summary' AND s.LayoutTemplate = 7 AND s.IsDeleted = 0
  AND ISJSON(s.WorkflowJson) = 1 AND JSON_VALUE(s.WorkflowJson, '$.section.cssClass') IS NOT NULL
  AND (N' ' + JSON_VALUE(s.WorkflowJson, '$.section.cssClass') + N' ') NOT LIKE N'% konnet-text-sm %';

COMMIT;
SELECT (SELECT COUNT(*) FROM @Changed) AS SectionsChanged;
SELECT p.Slug, s.PageTitle, JSON_VALUE(s.WorkflowJson, '$.section.cssClass') AS CssClass
FROM dbo.PageSection s JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId
WHERE p.Slug IN ('home/field-partner', 'home/apartment-partner', 'brand/dashboard') AND s.PageTitle = N'Summary' AND s.IsDeleted = 0;
/* Undo: UPDATE s SET s.WorkflowJson = JSON_MODIFY(s.WorkflowJson, '$.section.cssClass', LTRIM(REPLACE(N' ' + JSON_VALUE(s.WorkflowJson, '$.section.cssClass'), N' konnet-text-sm', N'')))
   FROM dbo.PageSection s JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId WHERE p.Slug IN ('home/field-partner', 'home/apartment-partner', 'brand/dashboard')
   AND s.PageTitle = N'Summary' AND s.IsDeleted = 0 AND ISJSON(s.WorkflowJson) = 1; */

/* Konnet draft metadata (PlatformDB): after Add Apartment saves, leave the form (test report #19: it said "Saved." and stayed
   on Save). A partner goes to their apartment list ("apartments"), an Admin to the Admin's Apartments page ("admin/apartments").
   Data only, draft rows only (publish Konnet after), idempotent. It adds "events.OnSave" and "routeRules" to the page's
   WorkflowJson next to the "form" setting that is already there; nothing else changes. The rule that sends an Admin to
   admin/apartments tests the signed-in user's landing route (admin/dashboard), the only role value the runtime gives a route rule.
   Aborts with no change if KONNET or the page apartments/add is missing. Undo: 02-konnet-add-apartment-after-save-revert.sql. */
SET XACT_ABORT ON;
SET NOCOUNT ON;
DECLARE @ProductId int = (SELECT Id FROM dbo.Product WHERE Code = 'KONNET' AND IsDeleted = 0);
IF @ProductId IS NULL THROW 50001, 'No live product with code KONNET', 1;
DECLARE @Page int = (SELECT TOP 1 p.Id FROM dbo.FeaturePage p JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId
                     WHERE f.ProductId = @ProductId AND f.IsDeleted = 0 AND p.IsDeleted = 0 AND p.Slug = 'apartments/add' ORDER BY p.Id);
IF @Page IS NULL THROW 50002, 'Page apartments/add is missing', 1;

DECLARE @Events nvarchar(max) = N'{"OnSave":[{"action":"validatePage"},{"action":"save"},{"action":"evaluateRouting"}]}';
DECLARE @Rules nvarchar(max) = N'[{"when":"{{Runtime.landingRoute}} == ''admin/dashboard''","route":"admin/apartments","replace":true},{"route":"apartments","replace":true}]';

BEGIN TRAN;
DECLARE @Flow nvarchar(max) = (SELECT WorkflowJson FROM dbo.FeaturePage WHERE Id = @Page);
IF NULLIF(LTRIM(@Flow), N'') IS NULL SET @Flow = N'{}';
IF ISJSON(@Flow) <> 1 THROW 50003, 'apartments/add has a WorkflowJson that is not JSON; fix it by hand first', 1;
DECLARE @New nvarchar(max) = @Flow;
IF JSON_QUERY(@New, '$.events.OnSave') IS NULL
    SET @New = JSON_MODIFY(@New, '$.events', JSON_QUERY(@Events));
IF JSON_QUERY(@New, '$.routeRules') IS NULL
    SET @New = JSON_MODIFY(@New, '$.routeRules', JSON_QUERY(@Rules));
UPDATE dbo.FeaturePage SET WorkflowJson = @New, ModifiedAt = SYSDATETIMEOFFSET() WHERE Id = @Page AND ISNULL(WorkflowJson, N'') <> @New;
PRINT CONCAT('apartments/add workflow changed: ', @@ROWCOUNT);
COMMIT;
SELECT WorkflowJson FROM dbo.FeaturePage WHERE Id = @Page;

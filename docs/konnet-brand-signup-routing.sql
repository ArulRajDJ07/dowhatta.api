/* Konnet draft metadata (PlatformDB): after OTP sign-up a new Brand Partner goes to Register Brand.
   Prepared, NOT run on dev and not published. Data only, no schema change, draft rows only. Idempotent.
   One transaction; aborts with no change if KONNET or the page onboarding/otp is missing, or if its routeRules are not
   the ones this script expects (then someone changed them: look before running). Publish Konnet afterwards.

   Why: a new Brand Partner landed on their dashboard with Brand "No options" in Create Post and Book, because nothing
   asked them to register a brand (konnet test, 26 Dec, item #7). The Register Brand page (brand/register) works; the
   Admin approves the brand before the partner can post, as now.

   What: onboarding/otp WorkflowJson routeRules get one more rule, before the "go home" rule:
     {{Result.isNewUser}} == true && {{Result.roleKey}} == 'BrandPartner'  ->  brand/register
   Returning users and the other roles route as before.
   Undo: konnet-brand-signup-routing-revert.sql (puts back the exact text). */
SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;

DECLARE @ProductId int = (SELECT Id FROM dbo.Product WHERE Code = 'KONNET' AND IsDeleted = 0);
IF @ProductId IS NULL THROW 50001, 'No live product with code KONNET', 1;

DECLARE @PageId int = (SELECT TOP 1 p.Id FROM dbo.FeaturePage p JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId
                       WHERE f.ProductId = @ProductId AND p.Slug = 'onboarding/otp' AND p.IsDeleted = 0 AND f.IsDeleted = 0 ORDER BY p.Id);
IF @PageId IS NULL THROW 50002, 'Page onboarding/otp not found', 1;

DECLARE @Home nvarchar(200) = N'{"when":"true","route":"{{Runtime.landingRoute}}"}]';
DECLARE @Brand nvarchar(400) = N'{"when":"{{Result.isNewUser}} == true && {{Result.roleKey}} == ''BrandPartner''","route":"brand/register"},';
DECLARE @Json nvarchar(max) = (SELECT WorkflowJson FROM dbo.FeaturePage WHERE Id = @PageId);

IF @Json LIKE N'%"route":"brand/register"%' BEGIN PRINT 'Already applied: no change.'; RETURN; END;
IF @Json IS NULL OR ISJSON(@Json) <> 1 THROW 50003, 'onboarding/otp has no valid WorkflowJson', 1;
IF CHARINDEX(@Home, @Json) = 0 THROW 50004, 'The routeRules of onboarding/otp do not end with the landing-route rule this script expects', 1;

BEGIN TRAN;
UPDATE dbo.FeaturePage SET WorkflowJson = REPLACE(@Json, @Home, @Brand + @Home), ModifiedAt = SYSDATETIMEOFFSET() WHERE Id = @PageId;
IF (SELECT ISJSON(WorkflowJson) FROM dbo.FeaturePage WHERE Id = @PageId) <> 1 THROW 50005, 'The result is not valid JSON; rolled back', 1;
COMMIT;

SELECT Id, Slug, WorkflowJson FROM dbo.FeaturePage WHERE Id = @PageId;

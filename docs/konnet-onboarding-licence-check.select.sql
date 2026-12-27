/* Read-only (PlatformDB). Why does the sign-up Documents step not ask a Bike for the driving license?
   The web code does (tested against docs/konnet-onboarding-screens.sql). Run this on the database the test used and
   compare with the expected values in the comments. Changes nothing. */
SET NOCOUNT ON;
DECLARE @ProductId int = (SELECT Id FROM dbo.Product WHERE Code = 'KONNET' AND IsDeleted = 0);

-- 1. Expected: DrivingLicense on onboarding/documents has RenderConditionExpression  {{Session.VehicleType}} == 'Bike'
--    (an empty one shows the license to everybody; a different text hides it), FieldType FileUpload, IsVisible 1, IsActive 1.
SELECT pg.Slug, fd.EntityFieldName, fd.FieldType, fd.IsVisible, fd.IsActive, fd.IsRequired, fd.RenderConditionExpression
FROM dbo.PageField fd
JOIN dbo.PageSection s ON s.Id = fd.PageSectionId AND s.IsDeleted = 0
JOIN dbo.FeaturePage pg ON pg.Id = s.FeaturePageId AND pg.IsDeleted = 0
JOIN dbo.ProductFeature f ON f.Id = pg.ProductFeatureId AND f.ProductId = @ProductId
WHERE fd.IsDeleted = 0 AND pg.Slug IN ('onboarding/documents','onboarding/vehicle','onboarding/profile')
ORDER BY pg.Slug, fd.DisplayOrder;

-- 2. Expected: onboarding/vehicle OptionsJson has "value":"Bike" (exactly), and its WorkflowJson has
--    setValue Session.VehicleType = {{Fields.VehicleType}}.
SELECT pg.Slug, fd.OptionsJson, pg.WorkflowJson
FROM dbo.FeaturePage pg
JOIN dbo.ProductFeature f ON f.Id = pg.ProductFeatureId AND f.ProductId = @ProductId
LEFT JOIN dbo.PageSection s ON s.FeaturePageId = pg.Id AND s.IsDeleted = 0
LEFT JOIN dbo.PageField fd ON fd.PageSectionId = s.Id AND fd.IsDeleted = 0 AND fd.EntityFieldName = 'VehicleType'
WHERE pg.IsDeleted = 0 AND pg.Slug = 'onboarding/vehicle';

-- 3. Expected: the active snapshot published AFTER those rows were set (compare PublishedAt with the script's run time),
--    and its payload carries the condition.
SELECT TOP 3 Id, Version, IsActive, PublishedAt,
       CASE WHEN PayloadJson LIKE '%Session.VehicleType%' THEN 'condition in payload' ELSE 'NO condition in payload' END AS Condition
FROM dbo.ApplicationContextSnapshot WHERE ProductId = @ProductId ORDER BY Id DESC;

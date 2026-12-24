/* Konnet draft metadata (PlatformDB): Add Apartment as the deck's step-by-step form. Needs the dowhatta.web stepped
   form ({"form":{"steps":true}}) and the counter for Stepper fields (FieldType 46). Data only, nothing published,
   idempotent, one transaction.
   - Page "apartments/add" fills one section at a time: Basic info, Contact, Event rules (Continue, then Save).
   - "Booking window (days)" and "Max visitors" become counters (− 0 +).
   The deck's State, Total households and Photos have no column in Apartments yet, so they are not added here. */
SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;

DECLARE @ProductId int = (SELECT Id FROM dbo.Product WHERE Code = 'KONNET' AND IsDeleted = 0);
IF @ProductId IS NULL THROW 50001, 'No live product with code KONNET', 1;
DECLARE @Page int = (SELECT TOP 1 p.Id FROM dbo.FeaturePage p JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId
                     WHERE f.ProductId = @ProductId AND p.Slug = 'apartments/add' AND p.IsDeleted = 0 ORDER BY p.Id);
IF @Page IS NULL THROW 50002, 'The Add Apartment page is missing', 1;
DECLARE @Now datetimeoffset = SYSDATETIMEOFFSET();

BEGIN TRAN;

UPDATE dbo.FeaturePage
SET WorkflowJson = JSON_MODIFY(ISNULL(WorkflowJson, N'{}'), '$.form', JSON_QUERY(N'{"steps":true}')), ModifiedAt = @Now
WHERE Id = @Page AND ISJSON(ISNULL(WorkflowJson, N'{}')) = 1 AND JSON_QUERY(ISNULL(WorkflowJson, N'{}'), '$.form') IS NULL;

UPDATE fd SET fd.FieldType = 46, fd.ModifiedAt = @Now
FROM dbo.PageField fd JOIN dbo.PageSection s ON s.Id = fd.PageSectionId
WHERE s.FeaturePageId = @Page AND s.IsDeleted = 0 AND fd.IsDeleted = 0
  AND fd.EntityFieldName IN ('BookingWindowDays', 'MaxVisitorsAllowed') AND fd.FieldType = 6;

COMMIT;

SELECT p.Slug, p.WorkflowJson, (SELECT STRING_AGG(fd.EntityFieldName, ', ') FROM dbo.PageField fd JOIN dbo.PageSection s ON s.Id = fd.PageSectionId
                                WHERE s.FeaturePageId = p.Id AND fd.FieldType = 46 AND fd.IsDeleted = 0) AS Counters
FROM dbo.FeaturePage p WHERE p.Id = @Page;

/* Undo:
DECLARE @P int = (SELECT TOP 1 p.Id FROM dbo.FeaturePage p JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId JOIN dbo.Product pr ON pr.Id = f.ProductId
                  WHERE pr.Code = 'KONNET' AND p.Slug = 'apartments/add' AND p.IsDeleted = 0 ORDER BY p.Id);
UPDATE dbo.FeaturePage SET WorkflowJson = NULLIF(JSON_MODIFY(WorkflowJson, '$.form', NULL), N'{}'), ModifiedAt = SYSDATETIMEOFFSET() WHERE Id = @P;
UPDATE fd SET fd.FieldType = 6, fd.ModifiedAt = SYSDATETIMEOFFSET() FROM dbo.PageField fd JOIN dbo.PageSection s ON s.Id = fd.PageSectionId
WHERE s.FeaturePageId = @P AND fd.EntityFieldName IN ('BookingWindowDays', 'MaxVisitorsAllowed') AND fd.FieldType = 46;
*/

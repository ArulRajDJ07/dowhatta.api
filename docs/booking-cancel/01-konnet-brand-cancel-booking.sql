/* Konnet draft metadata (PlatformDB): a Cancel button on the brand's "My bookings" list (page brand/dashboard, section
   "My bookings"). Data only, no schema change, nothing published. Idempotent, one transaction. NOT run by Claude on any
   database: review it, run it on dev, then republish Konnet.

   Needs the API change that adds POST api/product/booking/{id}/cancel and the "canCancel" field on GET booking/mine.
   The button is hidden when canCancel is false, i.e. for a booking that is already Cancelled or whose date has passed (in the Booking:TimeZone setting, Asia/Kolkata) and for rows that are not the
   caller's brand's (an apartment partner's rows). The server checks the same rule, so a hidden button is not the only guard.
   The section's existing WorkflowJson (OnLoad booking/mine, any row tap) is kept; only "rowActions" is added or replaced. */
SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
BEGIN TRAN;

DECLARE @ProductId int = (SELECT Id FROM dbo.Product WHERE Code = 'KONNET' AND IsDeleted = 0);
IF @ProductId IS NULL THROW 50001, 'No live product with code KONNET', 1;
DECLARE @Section int = (SELECT TOP 1 s.Id FROM dbo.PageSection s JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId
                        JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId
                        WHERE f.ProductId = @ProductId AND p.Slug = 'brand/dashboard' AND s.PageTitle = 'My bookings'
                          AND s.IsDeleted = 0 AND p.IsDeleted = 0 ORDER BY s.Id);
IF @Section IS NULL THROW 50002, 'Section "My bookings" of brand/dashboard not found', 1;
IF ISJSON((SELECT WorkflowJson FROM dbo.PageSection WHERE Id = @Section)) <> 1
    THROW 50003, 'The section has no valid WorkflowJson to add the button to; nothing changed', 1;

UPDATE dbo.PageSection
SET WorkflowJson = JSON_MODIFY(WorkflowJson, '$.rowActions', JSON_QUERY(
        N'[{"key":"cancel","label":"Cancel booking","style":"danger","httpMethod":"POST","url":"/api/product/booking/{{Row.id}}/cancel","confirm":"Cancel this booking?","hideWhen":{"canCancel":"false"}}]'))
WHERE Id = @Section AND WorkflowJson NOT LIKE N'%booking/{{Row.id}}/cancel%';

SELECT Id, LEFT(WorkflowJson, 300) AS WorkflowJson FROM dbo.PageSection WHERE Id = @Section;
COMMIT;

/* Undo (run by hand). Removes the button only when "rowActions" holds just the Cancel action; if the section has other row
   actions, edit its WorkflowJson by hand instead.
BEGIN TRAN;
UPDATE s SET WorkflowJson = JSON_MODIFY(s.WorkflowJson, '$.rowActions', NULL)
FROM dbo.PageSection s JOIN dbo.FeaturePage p ON p.Id = s.FeaturePageId JOIN dbo.ProductFeature f ON f.Id = p.ProductFeatureId JOIN dbo.Product pr ON pr.Id = f.ProductId
WHERE pr.Code = 'KONNET' AND p.Slug = 'brand/dashboard' AND s.PageTitle = 'My bookings' AND s.IsDeleted = 0 AND p.IsDeleted = 0
  AND s.WorkflowJson LIKE N'%booking/{{Row.id}}/cancel%' AND JSON_QUERY(s.WorkflowJson, '$.rowActions') LIKE N'[{"key":"cancel"%'
  AND JSON_VALUE(s.WorkflowJson, '$.rowActions[1].key') IS NULL;
COMMIT; */

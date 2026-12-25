/* Undo of 01-konnet-chat-assistant.sql (PlatformDB). NOT RUN anywhere. Removes only "app.chat" from Product.WorkflowJson of
   product KONNET; every other key stays. Safe to run twice. After it, publish Konnet again so the snapshot stops carrying the
   setting; until then the chat button stays. (Faster stop without a publish: set Chat:Enabled = false in the API.) */
SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;

DECLARE @ProductId int = (SELECT Id FROM dbo.Product WHERE Code = 'KONNET' AND IsDeleted = 0);
IF @ProductId IS NULL THROW 50001, 'No live product with code KONNET', 1;

BEGIN TRAN;
UPDATE dbo.Product
SET WorkflowJson = JSON_MODIFY(WorkflowJson, '$.app.chat', NULL), ModifiedAt = SYSDATETIMEOFFSET()
WHERE Id = @ProductId AND ISJSON(WorkflowJson) = 1 AND JSON_QUERY(WorkflowJson, '$.app.chat') IS NOT NULL;
PRINT CONCAT('products updated: ', @@ROWCOUNT);
COMMIT;

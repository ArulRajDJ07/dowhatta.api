/* Konnet: turn the chat assistant on (PlatformDB). NOT RUN anywhere: run by hand after Arul says yes. Data only, no schema change.
   Sets "app.chat" in Product.WorkflowJson of product KONNET (the "app" object reaches the snapshot as appSettings). Other keys
   in WorkflowJson, and other keys under "app" (e.g. footerLabels), are left as they are. Idempotent: running it again rewrites the
   same value. One transaction. Undo: 02-konnet-chat-assistant-revert.sql.

   It does nothing visible until ALL of these are true:
     1. API with the chat endpoints is deployed, with Chat:Enabled = true, a model key (Chat:ApiKey) and Runtime:DeploymentProductId set;
     2. the web with the chat panel is deployed;
     3. this script has run AND Konnet is published again from Studio (so the active snapshot carries the setting) and the pin moves.
   Roles: the people in "roles" see the chat; everyone else sees nothing. Edit the words and suggestions below before running if wanted. */
SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;

DECLARE @ProductId int = (SELECT Id FROM dbo.Product WHERE Code = 'KONNET' AND IsDeleted = 0);
IF @ProductId IS NULL THROW 50001, 'No live product with code KONNET', 1;
DECLARE @Now datetimeoffset = SYSDATETIMEOFFSET();

DECLARE @Chat nvarchar(max) = N'{
  "enabled": true,
  "name": "Konnet Assistant",
  "welcome": "Hi! I can look things up and prepare changes for you. Nothing is saved until you press Confirm.",
  "placeholder": "Ask me something",
  "roles": ["FieldPartner", "ApartmentPartner", "BrandPartner", "Admin"],
  "suggestions": {
    "FieldPartner": ["What are my tasks today?", "Add a new apartment", "Which of my apartments are not live yet?"],
    "ApartmentPartner": ["Show my booking forecast", "What bookings are coming up?", "Which days are available?"],
    "BrandPartner": ["Which apartments suit my promotion?", "How many households are in each apartment?", "Show my campaigns"],
    "Admin": ["Which partners are waiting for approval?", "Show all bookings this week"]
  }
}';
IF ISJSON(@Chat) <> 1 THROW 50003, 'The chat settings in this script are not valid JSON', 1;

BEGIN TRAN;
UPDATE dbo.Product
SET WorkflowJson = CASE WHEN ISJSON(WorkflowJson) = 1 AND JSON_QUERY(WorkflowJson, '$.app') IS NOT NULL
                        THEN JSON_MODIFY(WorkflowJson, '$.app.chat', JSON_QUERY(@Chat))
                        ELSE JSON_MODIFY(CASE WHEN ISJSON(WorkflowJson) = 1 THEN WorkflowJson ELSE '{}' END, '$.app', JSON_QUERY(N'{"chat":' + @Chat + N'}')) END,
    ModifiedAt = @Now
WHERE Id = @ProductId;
PRINT CONCAT('products updated: ', @@ROWCOUNT);
COMMIT;

SELECT JSON_QUERY(WorkflowJson, '$.app.chat') AS ChatSettings FROM dbo.Product WHERE Id = @ProductId;

-- Konnet: row tap and "Mark done" rules for the My Tasks list (page "tasks" id 11, section "Tasks" id 19).
-- Data only, no schema change. Idempotent: it sets the same JSON every time. Run on PlatformDB (dev), then
-- republish Konnet. OnRowClick opens tasks/{id}, which needs the task detail page (route "tasks/{id}") to exist
-- in the draft before publishing; until then remove the "OnRowClick" entry from the JSON below.
SET XACT_ABORT ON;
BEGIN TRAN;

IF NOT EXISTS (SELECT 1 FROM PageSection WHERE Id = 19 AND FeaturePageId = 11)
BEGIN
    RAISERROR('PageSection 19 on page 11 not found; nothing changed.', 16, 1);
    ROLLBACK;
    RETURN;
END

UPDATE PageSection
SET WorkflowJson = N'{"events":{"OnLoad":[{"action":"callApi","url":"/api/product/partnertask/mine","httpMethod":"GET","bindAs":"list"}],"OnRowClick":[{"action":"navigate","route":"tasks/{{Row.id}}"}]},"rowActions":[{"key":"start","label":"Start","httpMethod":"PATCH","url":"/api/product/partnertask/{{Row.id}}/status","body":{"status":"In Progress"},"hideWhen":{"status":"Completed"}},{"key":"done","label":"Mark done","httpMethod":"PATCH","url":"/api/product/partnertask/{{Row.id}}/status","body":{"status":"Completed"},"confirm":"Mark this task done?","hideWhen":{"status":"Completed"}}],"list":{"search":true}}'
WHERE Id = 19;

COMMIT;

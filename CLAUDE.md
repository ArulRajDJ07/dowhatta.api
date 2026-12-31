# DoWhatta: project context for Claude Code

Owner: product engineer, 16+ years, small product company. Stack: .NET (net10.0), Blazor, EF Core, MediatR, SQL Server.

Working style: plan first, small changes, always on a git branch, show a diff summary before finishing. **Ask before any change that touches snapshot format, licensing, or database schema.**

## What this system is

DoWhatta is a meta-driven platform. Products are defined as metadata in Studio, published as a versioned snapshot ("DAB", DoWhatta Application Binary), and executed by a runtime shell. Studio itself is a DoWhatta product (Product 4, "Product Builder", code `DESIGNPROD`).

Content hierarchy (each level has a type that drives behavior): `Organization > Product > Feature > Page > Section > Field`. "Epic" (a group of products) is a concept only; no Epic table exists. Workflow and config JSON can attach at several levels.

## Repos and projects

Web solution `DoWhatta-Master.sln` (repo `dowhatta.web`):

- `Higgs.Blazor.Library/`: `Higgs.Blazor` (controls, layout, builder, mobile shell), `Higgs.Blazor.Foundation` (HTTP/Polly, auth/token, session, models), `Higgs.Blazor.Theme`. UI only; no workflow or snapshot logic.
- `DoWhatta.Web.Platform`, `DoWhatta.Web.Studio`, `DoWhatta.WorkflowEngine` (action runner; not yet reviewed).
- Products: Apartments, Bewell, FieldNote, Joshbrains (also holds the generic `DoWhatta.Web.Product` shell), KonnectIN (project `KonnetIN`), StoreWings, Studio (+StudioMobile).

API solution (this repo, `dowhatta.api`):

- `DoWhatta.API.Platform`: multi-tenant platform API (Studio publishing, license, metadata CRUD).
- `DoWhatta.API.Product`: runtime/product API; has Konnet data and Apartments/Amenities/Maintenance controllers.
- `DoWhatta.API` (the older combined copy of both) was removed in Dec 2026; `DoWhatta.API.Platform` and `DoWhatta.API.Product` are current. Its code is still in git history.
- Shared: `DoWhatta.Platfrom` (sic; core runtime services), `DoWhatta.Platform.DTO`, `DoWhatta.Platform.Entities`, `DoWhatta.ModelCompiler` (small CLI, likely model generation, not the DAB compiler).

## Database tables (SQL Server)

`Organization`, `UserDetail`, `Product`, `ProductNavigation` (ParentId, Route, PageSectionId, Platform), `ProductFeature` (FeatureOrder, `WorkflowJson`), `FeaturePage`, `PageSection` (`SaveConfigJson`), `PageField` (FieldName, EntityFieldName, Value, Tooltip, OptionsJson, ValidationRulesJson, DataLookupJson, RenderConditionExpression), `EntityMetaModel` (DatabaseMarker, e.g. `ProductDb`), `EntityPropertyMetaModel`, `FieldControl`, `ApplicationContextSnapshot`.

## Config JSON shapes

- `WorkflowJson`: `stage`, `events` (`OnLoad`, `OnSave`, `OnFieldChange_<Field>`; each an ordered action list), `routeRules`, `assignmentRules`. Seen actions: `callApi`, `onrender`, `showMessage`, `setValue`, `validatePage`, `save`, `saveworkflowconfig`, `evaluateRouting`. Expressions look like `{{Fields.TableName}} + 'Model'`.
- `SaveConfigJson`: `mode` (internal/external), `url` with `{param}` templates, `httpMethod`, `payloadSource`, `parameters`, `payloadMap`, optional `ParameterBinding`.
- Seed scripts are hand-written `UPDATE` statements with hardcoded IDs (e.g. 1002, 1012, 1022, product 4). `Workflow.json` is likely an older version (it filters `ProductFeature` by `FeaturePageId`); `WorkflowConfig.sql` filters by `Id = 1002`. Note the property spelling `EnitityDataBinding` in the workflow JSON; keep it until the runtime is checked.
- Runtime shell reads `ProductSettings` (Environment, OrganizationId, ProductId, ProductVariant e.g. "KonnetIn", Title, Description).

## How it works today (verified in code)

1. **Publish:** `StudioPublishingController` > `PublishApplicationContextHandler` > `ApplicationContextSnapshotBuilder` copies rows (Product, Features, Pages, Sections, Fields, Navigation, Entities, EntityProperties) into one payload, serializes camelCase JSON, stores a new `ApplicationContextSnapshot` row (ProductId, Version, IsActive, PublishedAt, PayloadJson) and deactivates earlier ones.
2. **Runtime reads:** Product API `api/product/runtime/context` and `snapshot/active` (`[Authorize]`). Snapshot comes from JSON files in `Runtime/Snapshots` (`SnapshotProvider: "File"`, 60 s cache) via `ApplicationContextSnapshotStore`; a DB-backed handler also exists.
3. **Rendering (Higgs):** `HiggsControls.razor` switches on `HiggsControlType` (accordion, list view, wizard view, form view, detail view). `HiggsFormBuilder` switches on `HiggsFieldType`. `HiggsField` mirrors `PageField`.

## Known gaps and risks (do not assume these are fixed)

- Publish now runs `PublishValidator` (JSON, routes, dependencies, field types, role access) and stores a `SnapshotManifest` (content hash, min runtime version, base version, counts). Still missing: inheritance resolution, a signature, and migration steps.
- `ValidateLicenseKeyHandler` returns Studio navigation only; `ApplicationProductSnapshot` is null (TODO) and `PermissionLevel` is hardcoded "Standard". `LicenseSecurityService` not reviewed (expiry unknown).
- Unclear how a published snapshot moves from the Platform DB to the Product API (DB table vs files).
- Product API is tied to Konnet.
- Higgs: all projects target net10.0 but reference Components.Web 6.0.9 / 8.0.0; Sass targets run only for net6.0; `EntityFramework` 6.5.1 referenced from a UI library; typos in public names (`HiggsTexBox`, `HiggsToogleSwitch`, `HiggForEach`, `WIdht`).
- Not yet reviewed: `DoWhatta.WorkflowEngine`, `DoWhatta.Web.Product` (startup, routing, template selection), expression evaluator, schema migration, in-flight workflow versioning, mobile offline version compatibility.
- Connection strings are present in `appsettings.json`. **Never print or commit them**; move to user-secrets or environment variables.

## AI features that exist (checked in code, Dec 2026; see `docs/`)

- **Design by AI (Platform API, Studio):** chat proposes metadata changes (`AddFeature`, `AddPage`, `AddSection`, `AddField`, `AddMenuItem`, `GrantRoleAccess`, `SetSaveConfig`, `SetWorkflow`). A person edits and accepts; accept re-runs the publish checks; the model cannot save or publish. See `docs/design-chat.md`. Only exercised on Konnet-style scenarios so far.
- **MCP endpoint and chat assistant (Product API):** tools are generated from the published snapshot for the caller's roles, run with the caller's own token, and writes need Confirm. Both are off by default. See `docs/mcp.md`, `docs/chat.md`.

## Rules for working here

- Do not rename public types, routes, JSON property names, or table columns without asking; products depend on them.
- Any change to the snapshot payload must stay backward compatible or be versioned.
- Run `dotnet build` and existing tests after each change; report failures, do not hide them.
- Prefer small commits per concern. Never commit `bin/`, `obj/`, `.vs/`, or secrets.

## Suggested first tasks (propose a plan, wait for approval)

1. Read `DoWhatta.Web.Product` and `DoWhatta.WorkflowEngine`; trace one request: startup, snapshot load, route, template, `OnSave`. Write findings to `docs/trace.md`.
2. Decide which API codebase is current and list the duplicates.
3. ~~Design a DAB manifest and add validation to publish.~~ Done (`SnapshotManifest`, `PublishValidator`). Remaining: signature and migration steps.
4. Finish the license API snapshot hand-off.

## Business context

Direction: sell products built on the platform (FieldNote, Konnet, Apartments), not the platform itself. The framework is an internal engine; speed of building is no longer a differentiator. Favor changes that help ship and support customer-facing products.

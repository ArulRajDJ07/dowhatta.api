# dowhatta.api: component review

Date: 2026-12-04. Scope: every project in this repo, read only (no code changed, nothing built or run). Secret values are deliberately not reproduced here.

Severity: **Critical** = exploitable now if the API is deployed · **High** = data loss, outage or security weakness · **Medium** = correctness/maintainability · **Low** = cleanup.

## 1. Map

| Project | Kind | C# files / lines | In solutions | Role |
|---|---|---|---|---|
| `DoWhatta.API.Platform` | Web API | 204 / 4.1k | api, api-platform | Studio metadata CRUD, publishing, licensing, login |
| `DoWhatta.API.Product` | Web API | 97 / 1.7k | api, api-platform | Runtime context/snapshots, Konnet + Apartments data, product permissions |
| `DoWhatta.API` | Web API | 273 / 7.1k | api | Older combined copy of both; **only project with EF migrations** |
| `DoWhatta.Platfrom` (`DoWhatta.Platform.csproj`) | Library | 83 / 3.3k | all three | Startup wiring, auth, DB, DI scan, HTTP clients, webhooks, code generator, snapshot store |
| `DoWhatta.Platform.DTO` | Library | 62 / 1.4k | all three | Request/response models |
| `DoWhatta.Platform.Entities` | Library | 26 / 0.7k | all three | EF entity classes |
| `DoWhatta.ModelCompiler` | Console | 7 / 0.1k | api, api-platform | Wraps `dotnet ef migrations add/script` |

All target net10.0 with central package management (`Directory.Packages.props`). **There are no test projects.** Git history doesn't help date anything: the code was imported in bulk (Azure DevOps import 2026-05-06, everything touched again 2026-12-04).

## 2. Cross-cutting findings (affect every API)

### Critical

1. **Anyone can download every user's password without logging in.** `DoWhatta.API.Platform/Controllers/UserController.cs` has `[AllowAnonymous]` on the whole class. `GET api/platform/user` returns `UserResponse`, which **includes `Password`**, and `UserMapper` (`CreateMap<UserDetail, UserResponse>()`) copies it across, so the response lists every user with their plain-text password (item 3). `PUT api/platform/user/{id}` also overwrites any user (account takeover), and `POST` creates users. The legacy copy has the same problem (without the PUT). **If this API is deployed, treat all user passwords as exposed.**
2. **License keys can be forged.** `LicenseSecurityService.ValidateAndDecodeKey` accepts a "legacy" key with no signature: plain Base64 JSON `{"o":..,"p":..,"k":..}`. Anyone who knows an org ID and a product ID can make a key that validates. If `LicenseManagement:SigningKey` is missing, it also falls back to a hard-coded default key that's published in the source.
3. **Passwords are stored and compared in plain text.** `UserRepository.FindUserByEmailOrPhoneNumber` compares `user.Password == password` in SQL. The web clients also keep the password in `AppState.UserProfile.Password` in browser state.
4. **Real secrets are committed** in `appsettings.json` of all three APIs: SQL connection strings with passwords, the JWT `SecretKey` and (in Platform) the license `SigningKey`. The repo is private, but anyone with read access can sign their own JWTs and licenses. **Rotate all of them**, then move them to user-secrets / Key Vault (the Key Vault and App Configuration packages are already referenced).

### High

5. **No tenant isolation.** Authorization is only "is authenticated" (`AuthorizationPolicyProvider` builds one policy: `RequireAuthenticatedUser`). The Platform JWT carries only email/phone, user ID and role ID, and **no organization**. So any logged-in user of any product can change any org's products, pages and workflows, publish any product, and generate licenses for any org (`POST licensemanagement/generate`).
6. **The Product permission model is built but not used.** `PermissionAuthorizationHandler`, `ProductAuthorizationService` and `ProductUserAuthorization/Role/Permission` exist (see `DoWhatta.API.Product/AUTHORIZATION.md`), but no controller uses `[Authorize(Policy = "PERM:...")]`. It also needs an `org` claim, which the Platform token never issues.
7. **Snapshot endpoints don't check that the caller belongs to the org or product (IDOR).** `GET api/product/runtime/snapshot/active?organizationId=&productId=` and `context?organizationId=&productId=` take the IDs from the query string, so any authenticated user can read any tenant's full app definition.
8. **Swagger UI is on in production.** `ConfigureApplication` always calls `UseSwagger()`/`UseSwaggerUI()`; the environment check is commented out. Together with item 1, this documents the open endpoints for anyone.
9. **Exceptions leak to clients.** `GlobalExceptionMiddleware` is commented out, and handlers return `ex.Message` (for example `ValidateLicenseKeyHandler`). The anonymous license-validate endpoint also confirms whether a product or org ID exists.
10. **Refresh tokens aren't real.** `RefreshToken` just runs the login query again with a username and password. The generated refresh token is never stored or checked (the code is commented out).
11. **Webhooks allow SSRF.** `WebhookDispatcher` POSTs to any `CallbackUrl` a user saves (there's no allow-list, and internal or metadata addresses aren't blocked). It also swallows every exception, with no logging or retry.

### Medium

12. **Startup migrations are aimed at the wrong place.** `API.Platform` and `API.Product` call `Database.Migrate()` at startup, but **their assemblies contain no migrations**; the only ones are in `DoWhatta.API/Migrations/SqlServer/{Platform,Product}`. On EF Core 9+, this is probably a no-op or a startup failure (`PendingModelChangesWarning`), depending on the model. Auto-migrating production at startup is risky anyway. **Ask before changing (schema).**
13. `AddDowhattaAuthentication` calls `services.BuildServiceProvider()` during registration. That creates a second container (duplicate singletons) and is a known anti-pattern.
14. The DI scanner (`DependencyInjectionExtensions`) scans *every* loaded assembly and ignores the `compatibleAssemblies` it calculates. Registrations depend on what happens to be loaded.
15. In Platform's `Program.cs`, `ICodeOutputWriter` is registered twice (`LocalFileSystemWriter`, then `AzureDevOpsGitWriter`), so the comment "Local default, Git optional" is wrong: Git wins whenever a single writer is resolved.
16. CORS origins are hard-coded in each `Program.cs` (localhost:7092 and `dowhatta.azurewebsites.net`), so they can't be configured per environment.
17. The shared library `DoWhatta.Platform` pulls in ASP.NET, Swashbuckle, Service Bus, Key Vault, both SQL Server and SQLite, and a **pre-release** `SQLitePCLRaw.lib.e_sqlite3 2.1.12-pre…`. Every consumer gets all of it.

## 3. Per component

### DoWhatta.API.Platform (current platform API)
- **Structure:** controllers → MediatR handlers (`Features/<Area>/{Command,Query,Handler,Mapper}`) → repositories over `DoWhattaDBContext`. It's consistent and easy to follow.
- **Publishing** (`Studio/Publishing`). Besides the gaps already listed in CLAUDE.md (row copy, no validation, hash or manifest):
  - **High:** it isn't atomic. `DeactivateAll` saves, then `AddAsync` saves separately. If the insert fails, the product is left with **no active snapshot**.
  - **High:** `GetNextVersion` is read-then-write with no lock or unique index, so two publishes at the same time can both get the same version.
  - **Medium:** the builder doesn't check that the product exists. `Product = null` gets published as a valid snapshot.
  - **Medium:** there's no ownership check (see item 5).
- **Licensing:** see items 2, 5 and 9. Also, **High:** `ExpirationDate` is accepted and echoed back but is **not in the signed payload and never checked**, so licenses never expire. Keys aren't stored, so they can't be listed or revoked. The `k` value is decoded but never compared with anything.
- **Low:** leftover template file `WeatherForecast.cs`; folder typos `Webhookss`, `WorkflowHistorys`, `FindAllUserQueryHandlercs.cs`; `EntityPropertyMetaModelConfig .cs` and `IEntityMetaModelRepository .cs` have a space in the file name; `PageSections/Handler/FindAllProductFeatureHandler.cs` is named after the wrong area; `ProductNavigations/Handler/BulkAddPageFieldHandler.cs` is misnamed too. The root namespace is `DoWhatta.API`, the same as the legacy project, which makes the two easy to mix up.

### DoWhatta.API.Product (current runtime API)
- **Runtime:** there are two paths to a snapshot. `RuntimeController` reads from the file-based `ApplicationContextSnapshotStore` (`Runtime/Snapshots/*.json`, which holds only `sample-konnet-active.json`). `RuntimeContextController` reads `active/{productId}` from the DB. That's the open question from CLAUDE.md: Platform publishes to its own DB table, and nothing copies it into this folder or into the Product DB.
- **Snapshot store** (`DoWhatta.Platfrom/Core/Runtime/Stores`): **Medium:** every cache miss reads and deserializes *every* JSON file in the folder. That's fine for a handful of files but grows linearly with publishes. The cache is per instance, so it isn't shared across a scale-out.
- **Security:** a real permission model exists but isn't applied (item 6). `ProductContextResolver` has a sensible design (deployment-fixed product ID, org from claim) that would fit well once tokens carry `org`.
- **Konnet coupling:** `Program.cs` registers Konnet mappers directly and `Data/Konnet/*` lives inside this API, so a second product means editing this project. This matches the business direction (ship products) but should be a known decision.
- **Medium:** `snapshot/{snapshotId}` scans all files on every miss and has no tenant check.

### DoWhatta.API (legacy combined API)
- It's older than the split projects. It has **no** `LicenseManagement` or Product `Security` code, its `UserController` lacks `PUT`, and its routes have no `platform/` prefix (`api/user` vs `api/platform/user`). `Studio/Publishing` is identical to Platform's.
- **It still owns the EF migrations** (`Baselines_ApplicationContextSnapshot`, `BaselineProductTables`, 2026-01-26), and `ModelCompiler` targets it. So it can't simply be deleted: the migrations need a new home first.
- **Recommendation (task 2):** treat `API.Platform` + `API.Product` as current. Move the migrations to a dedicated project, point ModelCompiler at it, check which routes the deployed web apps call (the web repo builds URLs from config, which I didn't trace), then retire `DoWhatta.API`. **Confirm with the owner before editing or deleting.**

### DoWhatta.Platfrom (shared core)
- **Good:** consistent startup helpers (`AddPlatformServices`, `ConfigureApplication`), a MediatR validation pipeline, and HTTP clients with a shared base.
- **Issues:** items 8, 9, 11, 13, 14 and 17. `Builder/Temp.cs` looks like leftover scratch code. The project folder name `Platfrom` is a typo, but it's a folder name only (the csproj is `DoWhatta.Platform.csproj`). Renaming it changes paths in three `.sln` files and every ProjectReference, so it's low value and should be asked first.

### DoWhatta.Platform.DTO / DoWhatta.Platform.Entities
- These are plain models. **Critical:** `UserResponse` includes `Password` (item 1). Remove it from the DTO or ignore it in the mapper. The `UserDetail` entity stores `Password` in plain text (item 3). Any hashing change is a **schema change, so ask first**.

### DoWhatta.ModelCompiler
- **Broken or stale:** it runs `dotnet ef … --project DoWhatta.Migrations`, a project that doesn't exist. It stops and restarts a process called `DoWhatta.API` from `bin/Debug/net8.0` (the solution is net10.0). It also builds migration names from `DateTime.UtcNow`, so they can't be reproduced. It needs a rewrite or removal once the migrations have a real home.

## 4. Suggested order of fixes

Ordered by risk, smallest change first. **Each is its own branch, and each needs your approval.**

1. **Today, outside the code:** rotate the SQL passwords, JWT `SecretKey` and license `SigningKey`, because anyone with repo access has them.
2. **Most urgent code fix:** remove `Password` from `UserResponse`, and lock down `UserController`: only token/login and register stay anonymous; `GET` and `PUT` require auth (and an admin role for listing). It's a small change with no schema impact, but `Password` disappearing from the response is a DTO change, so check the web clients don't read it from this endpoint.
3. Remove the unsigned "legacy" license format and the default signing key, and fail at startup if the key is missing. *(Licensing: ask first.)*
4. Turn Swagger off outside Development, and turn the global exception middleware back on.
5. Make publish atomic (one transaction, plus a unique index on `(ProductId, Version)`). *(Schema and snapshot: ask first.)*
6. Add an `org` claim to tokens and enforce org ownership in Platform handlers and Product snapshot endpoints; then apply the existing `PERM:` policies.
7. Hash passwords (for example ASP.NET Core `PasswordHasher`) with a migrate-on-login path. *(Schema: ask first.)*
8. Add a test project. Start with license sign/verify, publish versioning, and auth on each controller (a reflection test that every controller has `[Authorize]` or an explicit, listed exception).

Then continue with the planned tasks: the request trace (task 1), retiring the duplicate API (task 2), the DAB manifest (task 3) and the license snapshot hand-off (task 4).

## 5. Not covered
- I didn't build or run anything; `dotnet` isn't on this shell's PATH.
- Handler-by-handler logic for every CRUD area wasn't read line by line. Findings above are from startup, auth, licensing, publishing, runtime, webhooks and the DI/DB plumbing.
- Which API the deployed web apps actually call (their URLs come from config).
- `DoWhatta.API/Features/*` beyond comparing it with the split projects.

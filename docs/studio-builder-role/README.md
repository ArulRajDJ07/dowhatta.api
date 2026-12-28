# Studio builder role

Studio (the Platform API's `api/platform/*` and `api/studio/*`) is for the people who build products. Konnet partners get a token from the same login, so before this change any of them could call it. Now the token must carry the role key **StudioBuilder** (a `ProductRole` of the Studio product, code `DESIGNPROD`).

**Still open to everyone:** token acquire, refresh and revoke, onboarding (OTP send and verify) and the license check. Nothing else on the Platform API. The partner apps read the published snapshot from the Product API, which this does not touch.

## Two ways to make someone a builder (can be mixed)
| | Role script (`01-...sql`) | Setting `Studio:BuilderUserIds` |
|---|---|---|
| Use when | A login dedicated to building, on an environment that has the Studio product (DESIGNPROD). | A login that must keep its app role (the Konnet Admin who also builds), or an environment with no DESIGNPROD (dev). |
| Effect on the user's role | **Replaces** it (one role per user). | None. |
| Database change | Data only (a role row, `UserDetail.RoleId`, a backup table). | None. |
| How | Run the script before the API goes live. | List the user ids (`UserDetail.Id`, shown by the precheck) in the API settings, e.g. `Studio__BuilderUserIds__0=1`. Empty by default. |
| Takes effect | After the user signs in again. | On the next request (the id comes from the validated token). |

Being an Admin of an app never makes anyone a builder; only the role or a listed id does.

## Rollout order (important)
1. Run `00-precheck.select.sql` (read-only; it also lists each user's id). It shows the products and their organizations, the users, and per user whether the products are in the user's own organization.
2. For role users: fill in the names in `01-studio-builder-role.sql` and run it **before the new API goes live**. For listed users: set `Studio:BuilderUserIds` before the API goes live too. Without at least one of them nobody can use Studio. It replaces each named user's role (one role per user) and saves the old one in `dbo.StudioBuilderRoleBackup`.
3. Deploy the API. Builders sign in again (or refresh) to get the role in their token.
4. Undo: `02-studio-builder-role-revert.sql` restores the roles. That does not undo the code; to open Studio again set `Studio:AllowAnySignedInUser=true` (emergency switch) or roll the API back.

The MCP endpoint of the Platform API follows the same rule (role or listed id).

## What is still not covered
Users of the same organization who hold the role. Product-level access (which builder may edit which product) is by organization only: `Product.OrganizationID` against `org_id` is checked for drafts (separate PR), not yet for the other Studio endpoints.

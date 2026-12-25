# Studio builder role

Studio (the Platform API's `api/platform/*` and `api/studio/*`) is for the people who build products. Konnet partners get a token from the same login, so before this change any of them could call it. Now the token must carry the role key **StudioBuilder** (a `ProductRole` of the Studio product, code `DESIGNPROD`).

**Still open to everyone:** token acquire, refresh and revoke, onboarding (OTP send and verify) and the license check. Nothing else on the Platform API. The partner apps read the published snapshot from the Product API, which this does not touch.

## Rollout order (important)
1. Run `00-precheck.select.sql` (read-only). It shows the products and their organizations, the users, and per user whether the products are in the user's own organization.
2. Fill in the builder user names in `01-studio-builder-role.sql` and run it **before the new API goes live**. It replaces each named user's role (one role per user) and saves the old one in `dbo.StudioBuilderRoleBackup`.
3. Deploy the API. Builders sign in again (or refresh) to get the role in their token.
4. Undo: `02-studio-builder-role-revert.sql` restores the roles. That does not undo the code; to open Studio again set `Studio:AllowAnySignedInUser=true` (emergency switch) or roll the API back.

The MCP endpoint of the Platform API needs the same role.

## What is still not covered
Users of the same organization who hold the role. Product-level access (which builder may edit which product) is by organization only: `Product.OrganizationID` against `org_id` is checked for drafts (separate PR), not yet for the other Studio endpoints.

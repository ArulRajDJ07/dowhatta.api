# Konnet v5: partner homes, role landing, options, onboarding flow

Fixes the gaps found in snapshot v4 (id 5) so the app can render Field Partner and Apartment Partner (and the rest) from the runtime snapshot. v4 is not changed; these scripts edit the Studio draft, then a publish makes v5.

## Run order (PlatformDB, dev)

Deploy the API changes of this PR first (both APIs). Then:

1. `00-konnet-v5-precheck.select.sql`: read-only. Keep the output. Also lists the ZZ_TEST leftovers.
2. `01-konnet-v5-metadata.sql`: one transaction, idempotent, aborts with no change if KONNET, a feature code, a page slug, a role or a menu category is missing. A second run changes nothing.
3. Publish Konnet: `POST api/studio/publishing/publish/{konnetProductId}`. Expect one warning, `PAGES_OPEN_TO_ALL` (the 5 onboarding pages, intended).
4. Org 1 is pinned to v4 (snapshot 5). It keeps getting v4 until the pin moves: `PUT` the pin to the new snapshot id when you want org 1 on v5.

Undo: `02-konnet-v5-revert.sql` puts the draft back to exactly what v4 was published from (checked: a publish after revert matches the v4 payload row for row, timestamps aside).

If `02-konnet-roles.sql` is ever rerun, it replaces the access of the four roles and drops the home-page access; run `01-konnet-v5-metadata.sql` again after it.

## Gaps and what fixes them

| # | Gap in v4 | Fix | Where |
|---|---|---|---|
| 1 | No partner home; everyone lands on `onboarding/role` | Partner Home feature with `home/field-partner` and `home/apartment-partner`, Mobile "Home" menus, role access. Per-role landing: `Product.WorkflowJson.roleLandingRoutes`; the runtime sends a user to their role's page, a user with no role yet still gets `onboarding/role`. Snapshot roles carry `landingRoute`. | SQL 1-3, runtime |
| 1 | Home has no data | `GET api/product/konnet/home/field-partner` (today X of N, next task, today's tasks, upcoming, my apartments) and `.../apartment-partner` (my apartments with listing state, upcoming bookings, counts) | API |
| 2 | Field Partner lacks `feature.partner-tasks.view` | The runtime now adds `feature.{key}.view` for every feature the user sees, including through one page | runtime |
| 3 | `onboarding/role`: no UserDetail entity, role names not keys, no `page.onboarding/role.view`, no next step | UserDetail entity meta model; options `[{value:"FieldPartner",text:"Field Partner"},...]` bound to `RoleKey`; open pages give `page.{key}.view/edit` to everyone; every onboarding page has SaveConfigJson and `routeRules` (role, mobile, otp, then profile for a new field partner, else the role's home) | SQL 4-5, runtime |
| 3 | Onboarding screens come before sign-in, but every runtime endpoint needs a token | `GET api/product/runtime/public/snapshot?organizationId&productId[&platform]` (anonymous): only pages with no role, their menus, role keys and landing routes | API |
| 4 | Listings Apartment dropdown has no source; apartment partners can't see their apartments | OptionsJson `{"lookup":"apartments"}`; `GET api/product/lookups/apartments` gives an apartment partner only their own (by contact number) and a brand partner only listed ones | SQL 6, API |
| 5 | Add Apartment MultiSelects have no options | Fixed lists. **Placeholder wording**: check before publishing | SQL 6 |
| 6 | Admin dashboard has no data | `GET api/product/konnet/home/admin` (counts, today's progress, today's task locations for the map; Admin only); the dashboard sections load from it | SQL 8, API |
| 7 | Save routes | All 5 (partnertask, apartmentavailability, brand, booking, promotionpost) exist on main | checked |
| - | Other dropdowns without options (task field partner/apartment, booking brand/apartment/event, post brand) | lookups `fieldpartners`, `apartments`, `brands`, `events` | SQL 6, API |
| - | List pages showed everyone's rows | My Tasks: `partnertask/mine`; My Apartments: `apartments/mine`; bookings and brand dashboard: `booking/mine`; Promote: `apartments/listed`. A field partner can move their own task on with `PATCH partnertask/{id}/status` | SQL 7, API |
| - | Apartments added by a field partner were not linked to them (`FieldPartnerID` stayed 0) | `POST apartments` records the signed-in field partner | API |
| - | **Publishing v5 would have broken org 1**: the pinned v4 row loses IsActive and the runtime refused it ("Snapshot is not active", 500) | A pinned snapshot is treated as the org's active one | API (bug fix) |

The publish validator also warns now on choice fields with no options (`FIELD_OPTIONS_MISSING`), unreadable options (`FIELD_OPTIONS_INVALID`) and bad role landing routes (`ROLE_LANDING_*`). On v4 it flags 8 fields.

## Contract for the app

**Runtime snapshot (additive; old snapshots read as before)**

- `roles[].landingRoute`: the role's home route, or absent.
- `fields[].options`: `[{value,text}]` read from OptionsJson when it is a list (strings or objects).
- `fields[].optionsSource`: `{lookup?, url, valueField, textField}` when OptionsJson names a source; GET the url (Product API) and use `value` / `text`.
- `optionsJson` is still passed through unchanged.

**Runtime context**

- `applicationState.landingRoute` is the role's home when the user has one (e.g. right after OTP sign-up), else the product landing route.
- `permissionModel.permissions` also has `feature.{key}.view` for visible features and `page.{key}.view/edit` for open pages.

**Section data sources** (section WorkflowJson): `{"events":{"OnLoad":[{"action":"callApi","url":"...","httpMethod":"GET","resultPath":"todayProgress","bindAs":"object|list"}]}}`. `resultPath` picks a property of the response; `bindAs` says whether the section shows one record or a list. Field `EntityFieldName` matches the response property, case-insensitive (JSON is camelCase). Several sections of a page share one URL; fetch it once. A Button field's `Value` is the route it opens. Home endpoints take `?date=yyyy-MM-dd` (the app's local day; default today in UTC).

**Onboarding flow** (page WorkflowJson `routeRules`, SaveConfigJson): `mode:"external", api:"platform"` posts to the Platform API. Values: `Session.RoleKey`, `Session.PhoneNumber` (kept between screens), `Result` (the save response), `Runtime.landingRoute`. After OTP the app stores the token, fetches the runtime context again (`reloadRuntimeContext`, a new action name) and routes. `DoWhatta.WorkflowEngine` is not reviewed yet: these action names follow the ones seen in WorkflowJson (`validatePage`, `setValue`, `save`, `evaluateRouting`) plus `reloadRuntimeContext`; adjust to what the engine runs.

## Matching "mine" by mobile number

Partner rows have no user id yet, so the API finds the caller's rows by the mobile number in the token (last 10 digits): field partner by `FieldPartner.MobileNumber`, apartment partner by `Apartments.ContactNumber`, brand partner by `Brand.Phone`. A proper owner column would be a schema change; not done.

## Not changed (flags)

- Refresh token lifetime is 120 minutes (`JwtSettings:RefreshTokenLifetime`); about 30 days (43200) is usual for a mobile app.
- ZZ_TEST rows on dev (product 2 `ZZ_TEST Flow`, feature 10, page 22, entity 9 `ZZTestItem`, soft-deleted apartment 4): listed by the precheck, not deleted.

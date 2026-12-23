# Server-side write checks (Product API)

`WriteGuardFilter` runs before model binding on every POST, PUT, PATCH and DELETE under `api/product/`.

1. **Caller:** no valid token is a plain 401 (the `[Authorize]` challenge). A token with no `org_id` is a 403.
2. **Tenant:** `organizationId`, `productId`, `userId`, `createdBy`, `modifiedBy`, `createdAt`, `modifiedAt` and `isDeleted` are removed from the JSON body; the organization comes from the token (`ApplyOrganizationScope` on insert, EF query filters on read and update, so another organization's record is a 404).
3. **Role:** the write is matched to a page of the active snapshot by method and path (page or section `SaveConfigJson` `url`/`editUrl`, non-GET `callApi` actions and `rowActions` in `WorkflowJson`; `{param}` and `{{Row.id}}` stand for one segment). A save needs `page.{key}.edit` in one of the caller's roles, a row action `page.{key}.view`. A page with no role attached is open. 403 otherwise.
4. **Validation:** the body is checked against that page's published fields: `isRequired` (only when `renderConditionExpression` says the field is shown), `validationRulesJson` (`minLength`, `maxLength`, `min`, `max`, `pattern`/`regex`, `email`, `phone`), the field type (number, date, time, email, telephone) and lookup fields (the value must be one the caller may pick). 400 `ValidationProblemDetails` keyed by `entityFieldName`.

Writes that no published page declares (files, for example) get checks 1 and 2 only. Set `WriteGuard:DenyUnmatched` to `true` to refuse them.

Errors are `application/problem+json`: 403 title "You don't have access to do that.", 404 title "Not found" with no detail, 500 "Something went wrong." with no exception text. Every one carries `traceId`, which is the request's `X-Correlation-Id` when sent.

The rules come from the snapshot, so they apply after the page metadata (see `docs/konnet-task-detail-and-saves.sql`) is published. Until then a write is only checked for caller and tenant.

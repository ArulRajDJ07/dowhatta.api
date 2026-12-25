# MCP endpoint (Product API)

An AI agent (a chat assistant, or any MCP client) can use the Product API through one endpoint, `POST /mcp` (Streamable HTTP, stateless). It is **off by default**.

## Turn it on

| Setting | Default | Meaning |
|---|---|---|
| `Mcp:Enabled` | `false` | Nothing is mapped and no tool exists unless true. |
| `Mcp:Path` | `/mcp` | Route of the endpoint. |
| `Mcp:InternalBaseUrl` | first listening address | Where the tools call this API (e.g. `http://localhost:5000`). Never read from the request, so a forged Host header cannot redirect the caller's token. |
| `Mcp:ConfirmationMinutes` | `5` | How long a preview's confirmation stays valid. |
| `Mcp:AllowedPages` | empty (all permitted pages) | Page keys the tools may come from. Use it to roll out one area at a time, e.g. `tasks`, `apartments/add`. |
| `Mcp:IncludeOpenPages` | `false` | Pages with no role attached are open to every signed-in user in the app. The agent is not given them unless this is true. |
| `Mcp:MaxResponseChars` | `20000` | Longest answer returned to the model. |

It also needs `Runtime:DeploymentProductId` (the product this deployment serves). The write guard does nothing without a product id, so **MCP refuses every call without one** rather than run unguarded.

If the API runs on more than one instance, share the ASP.NET Core Data Protection key ring between them (the confirmation tokens are protected with it); otherwise a confirmation made on one instance is refused on another and the agent just previews again.

## How it works

- **Sign-in:** the caller sends the same bearer token as the app. The endpoint requires it (401 otherwise). Identity, organization and roles come from the token only; the model cannot supply them.
- **Tools come from the published snapshot**, not from code, so they work for every product. For the caller's roles it offers:
  - a page save (`SaveConfigJson` url / editUrl) as `<page>_save` (POST) or `<page>_update` (PUT/PATCH), with the page's fields as input (required, choices, lookups);
  - a row action or other write a page declares as `<page>_<method>`;
  - a GET a page loads as `<page>_read`;
  - `lookup_options` to find the id behind a "pick a record" field.
  A tool exists only when the same checks the guards use allow it (`page.{key}.edit` to save, `page.{key}.view` otherwise). File and image fields stay in the app.
- **Every call goes through the API again** with the caller's own token, so authentication, tenant filters, `ReadGuardFilter`, `WriteGuardFilter` (role, field rules, lookups) and the handlers' own rules all run as for the app. The agent can never do more than the signed-in user.
- **Confirm before saving:** a write tool first returns `confirmation_required` with the values and a token, and sends nothing. The model must show the user and, only after they agree, call again with the same values and the token. The token is time-limited and bound to organization, user, tool, path and values; changed values or another user make it invalid, with a message that says which. **It works once:** it is spent when the confirming call arrives, before anything is sent, so two calls at the same moment cannot both pass. A failed send does not give it back (after a timeout or a 500 nobody knows whether it happened), so the agent previews again and checks first. The used tokens are remembered in memory per instance: with more than one instance, or after a restart, a token could be replayed once on another instance before it expires (default 5 minutes). Closing that needs a shared store (`IUsedConfirmations`), for example a distributed cache or a table (a schema change, ask first). Values are also checked against the published field rules at preview time (`needs_changes`, no token).
- This is a safeguard against the model skipping the step, not a replacement for the client asking the user: the chat client must show the preview to a person. Tools carry `readOnlyHint` / `destructiveHint` annotations for clients that prompt on them.
- Every call is logged (tool, user id, organization, method, path, status). Values are not logged.

## Not included

- Publishing, pinning snapshots and approvals are not product writes: they live on the Platform API and are not exposed.
- No household-profile data and no database change.

## Try it

Enable it locally (`Mcp:Enabled=true`, `Runtime:DeploymentProductId=<id>`), sign in to get a token, then connect any MCP client to `http://localhost:<port>/mcp` with header `Authorization: Bearer <token>`.

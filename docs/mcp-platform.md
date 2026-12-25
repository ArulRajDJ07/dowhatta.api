# MCP endpoint (Platform API)

Lets an AI agent work with **drafts** of metadata changes through `POST /mcp` (Streamable HTTP, stateless). **Off by default.** The Product API has its own endpoint (see `mcp.md` once PR 69 is merged).

## Tools (fixed, four)

| Tool | Does |
|---|---|
| `list_drafts` | Drafts of a product (optional status filter). |
| `get_draft` | One draft with items and validation. |
| `check_draft` | Checks a draft against the product as it is now; changes nothing. |
| `create_draft` | Asks the AI builder to write a draft from a plain-words ask. Previewed and confirmed first (it costs a model call). |

**Not offered, on purpose:** approve, reject, remove item, publish, pin or unpin a snapshot, code generation and every other Studio write. A draft changes nothing until a person approves it in Studio. Hand-written draft items are not accepted from the agent either.

## Settings (section `Mcp`)

| Setting | Default | Meaning |
|---|---|---|
| `Enabled` | `false` | Nothing is mapped unless true. |
| `Path` | `/mcp` | Route. |
| `InternalBaseUrl` | first listening address | Where the tools call this API. Never read from the request. |
| `AllowedProductIds` | empty (any product) | Limits the agent to these products. |
| `ConfirmationMinutes` | `5` | Validity of a confirmation. |

## How it is kept safe

- Needs the same bearer token as Studio; 401 otherwise.
- Each call goes to the Studio API again with the caller's own token, so its authentication and rules apply. The agent cannot do more than the signed-in user.
- `create_draft` returns a preview and a time-limited token bound to the user, path and values; only the same values with that token are sent. If the API runs on more than one instance, share the Data Protection key ring.
- The chat client must still show the preview to a person.

## Known gap this does not fix

Products have no organization on the Platform side, and the drafts API checks only that the caller is signed in. Any Platform user can reach any product's drafts, with or without MCP. Use `AllowedProductIds` for the agent until Studio access is scoped.

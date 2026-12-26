# Chat assistant (Product API)

A simple chat assistant that uses the MCP tools (see `mcp.md`). Same rules as MCP: the person only gets tools their role is allowed, every call runs with their own sign-in, and nothing is saved until they press Confirm.

## Turn it on

| Setting | Meaning |
|---|---|
| `Chat:Enabled` | `true` registers the chat endpoints. Default `false` (endpoints answer 404). |
| `Chat:Provider` | `Anthropic` (default) or `Fake` (scripted, for tests and screenshots, no key). |
| `Chat:ApiKey` | The model key. Key Vault name `Chat--ApiKey`, or user-secrets. Never in appsettings. |
| `Chat:Model` | Default `claude-haiku-5-5`. Change freely; nothing else depends on it. |
| `Chat:MaxMessagesPerHour` | Per person, default 30. |
| `Chat:MaxModelCalls`, `MaxTokens`, `MaxHistoryMessages`, `MaxMessageChars`, `TimeoutSeconds` | Bounds on one message. |

It also needs `Runtime:DeploymentProductId` (as MCP does). `Mcp:Enabled` is not required.

## Metadata (no schema change)

In `Product.WorkflowJson`, under the `app` key (it reaches the snapshot as `AppSettings`):

```json
{ "app": { "chat": {
  "enabled": true, "name": "Konnet Assistant", "welcome": "...", "placeholder": "Ask...",
  "roles": ["FieldPartner", "ApartmentPartner", "BrandPartner"],
  "suggestions": { "FieldPartner": ["What are my tasks today?"], "BrandPartner": ["..."] }
} } }
```

Konnet's setting is in `docs/konnet-chat/01-konnet-chat-assistant.sql` (undo: `02-...-revert.sql`); neither has been run. A publish is needed after it.

No `chat` entry means no chat for that product. `roles` is optional (all roles when absent). `suggestions` can also be a plain list.

## Endpoints (`[Authorize]`)

- `GET api/product/chat/config` shows what the web needs to draw the panel.
- `POST api/product/chat/message` takes text history only; returns `status` (`ok`, `unavailable`, `busy`, `error`), `reply`, and `pending` previews.
- `POST api/product/chat/confirm` is the only place a confirmation token is used. The token goes to the browser, never to the model.

## Safety

- The model cannot confirm: tokens are removed from its tool schemas and from anything it sends; it is told the preview was shown.
- Record text goes to the model inside `<data>` blocks and is described as data, not instructions.
- A failing model or a missing key gives a polite message, with no key or provider details.

## Known limits

The per-person limit and the used-confirmation list are in memory, per instance. With more than one instance the limit is per instance and a token could be reused across instances inside its short life. Move both to a shared store before scaling out.

## Cost (estimate, Anthropic pricing page)

A typical chat is about five model calls, ~25k input tokens (mostly cached) and ~1.5k output: Haiku 5.5 about $0.003, Sonnet 5.6 about $0.065.

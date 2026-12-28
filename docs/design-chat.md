# Design by AI (Platform API)

A Studio builder describes a feature in a chat. The AI asks questions and proposes changes to the product's metadata (features, pages, sections, fields, menus, role access). The web shows the proposal on the canvas. Nothing is saved until the builder accepts it. Publishing then makes the same snapshot as today.

It sits on the AI drafts (`api/studio/products/{id}/drafts`, see `AiDraftsController`): the chat produces draft items, accepting stores them as a draft and applies it with the same checks (publish validator, approve). **No new table or column.** The chat is stateless: the web sends the conversation each time.

## Endpoints (`StudioBuilder` policy, own organization's products only)

| | |
|---|---|
| `GET api/studio/products/{id}/design-chat/config` | `{ available, provider: "claude" \| "standin", model }` |
| `POST .../design-chat/message` | One turn. Body `{ messages: [{role, text}], pendingItems?: [{kind, ref, rationale, payload}] }`. `pendingItems` is the proposal now on the canvas (minus what the builder removed). Returns `{ status: ok\|unavailable\|error, reply, question?: {text, choices}, proposal?: {summary, items, validation, newColumns}, provider }`. `proposal.items` is always the whole proposal. Each item has `displayName` and `parent` (`{kind: feature\|page\|section\|menu, ref?, id?}`). |
| `POST .../design-chat/accept` | Body `{ ask, summary?, items }`. Writes the rows. Returns `{ draft, createdIds, created }` (`createdIds`: ref to new row id; items without a ref are keyed `item:N`). 400 `{errors, warnings}` if the items would add publish errors (a rejected draft is left as a record, no rows are written). |

Item kinds: `AddFeature`, `AddPage`, `AddSection`, `AddField`, `AddMenuItem` (type `Menu` or `Category`), `GrantRoleAccess` (an existing role by `roleKey`), `SetSaveConfig`, `SetWorkflow`, `AddEntityProperty` (never applied: a person adds the column in the code builder). A new feature's default page is the page named by `defaultPageRef`, else its first page. New roles and new entities are not created by the chat.

## Settings (`AiBuilder`)

| Setting | Meaning |
|---|---|
| `ApiKey` | The model key. **Key Vault secret `AiBuilder--ApiKey`** (or env `AiBuilder__ApiKey`). Never in appsettings or chat. Without it `config.available` is false and messages answer `unavailable`. |
| `Provider` | `Claude` (default) or `StandIn`. |
| `Model`, `Effort`, `MaxTokens`, `MaxModelCalls`, `MaxItems` | Existing settings; one chat turn can use up to `MaxModelCalls` model calls. |
| `ChatMessagesPerHour` | Per person, default 60, in memory per instance (a cost guard). |

`Provider=StandIn` plays one fixed conversation (add a Site Visits feature: who uses it, what a visit records, menu, roles) with no model, so Studio can be built and tried before the key is there. It is ignored in Production. It reads the product's real roles and menu categories, so its proposals go through the real checks.

## Safety

- Studio builders only; a product of another organization answers 404.
- The model can only call `propose_*`, `remove_item` and `ask_user`. It cannot save, approve or publish.
- Accept re-checks against the product as it is then, and applies in one transaction.
- Product metadata goes to the model as data in the system prompt; the builder's text is the only user input.

## Checked on a local copy (28 Dec 2026)

Local SQL Server with the Konnet rebuild, Platform API with `Provider=StandIn`: the five-turn script, accept (19 rows: 1 feature, 2 pages, 3 sections, 9 fields, 2 menus under the existing Field Partner category, 2 role grants), then `POST api/studio/publishing/publish/1` gave snapshot version 1 with 11 features. Nothing outside the local database was touched.

# Secrets: Key Vault, environment variables, user-secrets

`appsettings.json` no longer holds secrets. Both APIs read these settings, and stop at startup with a list of anything missing (values are never logged):

| Setting | Platform API | Product API | Key Vault secret name | Environment variable |
|---|---|---|---|---|
| `AppSettings:DowhattaDB:PlatformDBConnectionString` | yes | yes | `AppSettings--DowhattaDB--PlatformDBConnectionString` | `AppSettings__DowhattaDB__PlatformDBConnectionString` |
| `AppSettings:DowhattaDB:ProductDBConnectionString` | yes | yes | `AppSettings--DowhattaDB--ProductDBConnectionString` | `AppSettings__DowhattaDB__ProductDBConnectionString` |
| `AppSettings:JwtSettings:SecretKey` (32+ chars, same value in both APIs) | yes | yes | `AppSettings--JwtSettings--SecretKey` | `AppSettings__JwtSettings__SecretKey` |
| `LicenseManagement:SigningKey` (32+ chars) | yes | no | `LicenseManagement--SigningKey` | `LicenseManagement__SigningKey` |

Key Vault names use `--` where configuration uses `:`; `KeyVaultSecretManager` maps them back.

## Azure (App Service + Key Vault)

1. Create a Key Vault (or reuse one) and add the four secrets above with **new** values (see Rotation).
2. Turn on the system-assigned managed identity of each App Service (Platform API, Product API).
3. Give each identity read access to secrets: role **Key Vault Secrets User** on the vault (RBAC), or a Get/List secret access policy.
4. In each App Service, add the app setting `AzureKeyVaultEndPoints` = `https://<vault-name>.vault.azure.net/`.
5. Restart. The startup code (`AddApplicationConfiguration`) adds Key Vault with `DefaultAzureCredential` when that setting is present.

App Service application settings (environment variables) work too, without Key Vault, if you prefer.

## Local development

```bash
cd DoWhatta.API.Platform
dotnet user-secrets set "AppSettings:DowhattaDB:PlatformDBConnectionString" "<connection string>"
dotnet user-secrets set "AppSettings:DowhattaDB:ProductDBConnectionString" "<connection string>"
dotnet user-secrets set "AppSettings:JwtSettings:SecretKey" "<32+ random chars>"
dotnet user-secrets set "LicenseManagement:SigningKey" "<32+ random chars>"
cd ../DoWhatta.API.Product   # same first three
```

User secrets load only when `ASPNETCORE_ENVIRONMENT=Development`. To use Key Vault locally instead, set `AzureKeyVaultEndPoints` and sign in with `az login`.

## Rotation (needed: the old values are in git history)

1. SQL: change the password of the SQL login(s) used by the dev connection strings (or move to Entra ID / managed identity auth).
2. JWT: generate a new `SecretKey`. Every issued token becomes invalid; users sign in again.
3. License: a new `SigningKey` invalidates license keys signed with the old one. Re-issue licenses, or keep the old key until they are replaced.
4. Put the new values in Key Vault, restart both APIs.

The old `DoWhatta.API` project has been removed, but its `appsettings.json` with the old secrets is still in git history, so rotating them (above) is still needed.

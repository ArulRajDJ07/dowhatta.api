# Azure beta deployment (Platform API, Product API, Konnet web)

Region Central India, one Linux App Service plan (B1) with three web apps, Azure SQL, Key Vault, Blob storage. No Front Door.

## App settings (each API; values in Key Vault, never in the repo)
See `docs/secrets.md` for the four required secrets and `AzureKeyVaultEndPoints`. Also set on both APIs:
- `ASPNETCORE_ENVIRONMENT=Production` (the OTP code is only returned to the caller in Development)
- `Onboarding__ReturnCodeInResponse=false`
- Platform API only: `Studio__BuilderUserIds` (users who may publish)
- `AppSettings__JwtSettings__...` refresh lifetime of about 30 days (43200 minutes) before real users sign in
- Web app (Konnet mode): the Platform and Product API base URLs and `ProductSettings` for Konnet; turn on **Web sockets** (Blazor Server) and keep ARR affinity on.

## Deploy
Actions > Deploy to Azure > Run workflow. It runs the tests, publishes and deploys. Variables it needs are listed at the top of `.github/workflows/deploy-azure.yml`.

## Before the address goes live
Reset the SQL password, change the seeded test users' passwords (Admin first), new JWT and license signing keys, remove local/office IPs from the SQL firewall, and move uploads off local disk (or keep `Files:Root` under `/home` on App Service, which survives redeploys but is not backed up, as a stop-gap for a single instance).

# Azure beta deployment (Platform API, Product API, Konnet web)

Same region as the database, one Linux App Service plan (B1) with three web apps, Azure SQL, Key Vault, Blob storage. No Front Door.

## App settings (each API; values in Key Vault, never in the repo)
See `docs/secrets.md` for the four required secrets and `AzureKeyVaultEndPoints`. Also set on both APIs:
- `ASPNETCORE_ENVIRONMENT=Production` (the OTP code is only returned to the caller in Development)
- `Onboarding__ReturnCodeInResponse=false`
- Platform API only: `Studio__BuilderUserIds` (users who may publish)
- `AppSettings__JwtSettings__...` refresh lifetime of about 30 days (43200 minutes) before real users sign in
- Web app (Konnet mode): the Platform and Product API base URLs and `ProductSettings` for Konnet; turn on **Web sockets** (Blazor Server) and keep ARR affinity on.

## OTP texts (Platform API, Twilio)
Without these the API only logs codes and nobody can sign in with a code. In the Azure portal: **App Services > dowhatta-platform-api > Settings > Environment variables > App settings > Add**. Add each below, then **Apply** (the app restarts).
- `Twilio__AccountSid` (starts with AC) and `Twilio__AuthToken`: from the Twilio console. Mark them as secrets; move to Key Vault later as `Twilio--AuthToken`.
- `Twilio__MessagingServiceSid` (starts with MG), or `Twilio__From` (a Twilio number or approved sender ID) if there is no Messaging Service.
- `Twilio__MessageTemplate`: the SMS text with `{code}` and `{minutes}`. For an India DLT sender it must match the registered template word for word.
- `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true`: so the per-IP limit sees the caller's address, not Azure's proxy.
- Optional: `Sms__Provider=Log` turns texts off without removing the keys. Cost guards (defaults): `Onboarding__AllowedCountryCodes__0=91` (India only), `Onboarding__MaxSendsPerHour=5` per number, `Onboarding__MaxSendsPerIpPerHour=30`, `Onboarding__DailySendCap=1000` in total.
- Keep `Onboarding__ReturnCodeInResponse=false`.

## Deploy
Actions > Deploy to Azure > Run workflow. It runs the tests, publishes and deploys. Variables it needs are listed at the top of `.github/workflows/deploy-azure.yml`.

## Before the address goes live
- SQL password: the owner decided to keep it for the beta. Keep it only in Key Vault or app settings. To limit the risk, set the SQL firewall to the apps' outbound IP addresses plus the owner's machine, and turn off "Allow Azure services" and any wide ranges.
- Raise the seeded test users' passwords (Admin first) once more just before the address goes live.
- Web sign-in bug (previous user's token reused on a shared browser): its fix PR in dowhatta.web must be merged and in the deployed build before the address is shared.
- New JWT and license signing keys.
- Move uploads off local disk (or keep `Files:Root` under `/home` on App Service, which survives redeploys but is not backed up, as a stop-gap for a single instance).

## Uploads in Blob storage
Set `Files__BlobServiceUri=https://<account>.blob.core.windows.net` on the Product API (container `files` is created private on first upload; change with `Files__BlobContainer`). The app signs in with its managed identity: give it the role **Storage Blob Data Contributor** on the account, and turn off public blob access on the account. With no `Files__BlobServiceUri`, files stay on local disk under `Files:Root` as before (local runs, tests). Existing files on disk are not moved automatically.

## Google sign-in (Platform API; off until set)
Lets a person sign in to Konnet or Studio with a Google account. Mobile-number sign-in is unchanged. Only an **existing, active** user whose user name is the Google email can sign in (no account is created, no role is given), so Studio still needs the StudioBuilder role or a `Studio__BuilderUserIds` entry on that user.
1. Google Cloud console > APIs & Services > OAuth consent screen (External, add the app name and your email), then Credentials > Create credentials > OAuth client ID > **Web application**.
2. **Authorized JavaScript origins** (no trailing slash, no path): the address of each web app, e.g. `https://dowhatta-studio.azurewebsites.net` and the Konnet web app's address, and `https://localhost:<port>` for local runs. The button uses Google's ID-token flow, so no redirect URI and no client secret are needed.
3. Platform API app settings: `GoogleSignIn__Enabled=true` and `GoogleSignIn__ClientId=<id>.apps.googleusercontent.com` (the client id is public). Apply.
4. Who can sign in: a user whose user name is the Google email (password users), **or** a Google email linked to an existing user in settings. Konnet users sign in with a mobile number and their user name is that number, so link them: `GoogleSignIn__Links__0__Email=name@gmail.com` and `GoogleSignIn__Links__0__UserId=<UserDetail.Id>` (next index for the next person). No database change; the user must exist and be active. Fine for a few admins and builders; for all partners a stored email per user is needed (a schema change, not done).

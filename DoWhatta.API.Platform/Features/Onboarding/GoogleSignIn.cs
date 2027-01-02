using System.ComponentModel.DataAnnotations;
using System.IdentityModel.Tokens.Jwt;
using DoWhatta.API.Data.Repositories.Interface;
using DoWhatta.API.Features.UserToken;
using DoWhatta.Platform.Core.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

namespace DoWhatta.API.Features.Onboarding
{
    /// <summary>"GoogleSignIn" section of appsettings. Off until Enabled is true and ClientId is set.</summary>
    public sealed class GoogleSignInSettings
    {
        public const string SectionName = "GoogleSignIn";
        public bool Enabled { get; set; }
        /// <summary>OAuth client id from Google Cloud (ends .apps.googleusercontent.com). Public; the browser needs it.</summary>
        public string ClientId { get; set; } = string.Empty;
        /// <summary>Discovery document that lists Google's signing keys. Overridable for tests.</summary>
        public string MetadataAddress { get; set; } = "https://accounts.google.com/.well-known/openid-configuration";
        /// <summary>
        /// Google emails linked to existing accounts by id, for people whose user name is not their email (Konnet users sign in with a
        /// mobile number, and their user name is that number). Set in app settings, e.g. GoogleSignIn__Links__0__Email and
        /// GoogleSignIn__Links__0__UserId. No database change; an account still needs to exist and be active.
        /// </summary>
        public List<GoogleLink> Links { get; set; } = new();
        public bool IsOn => Enabled && !string.IsNullOrWhiteSpace(ClientId);
    }

    public sealed class GoogleLink
    {
        public string Email { get; set; } = string.Empty;
        /// <summary>UserDetail.Id of the account this Google email signs in to.</summary>
        public int UserId { get; set; }
    }

    public sealed record GoogleConfigResponse(bool Enabled, string? ClientId);

    public sealed class GoogleSignInRequest
    {
        /// <summary>The ID token (credential) Google gave the browser.</summary>
        [Required] public string IdToken { get; set; } = string.Empty;
    }

    public sealed record GoogleSignInResponse(string Token, string RefreshToken, int UserId, int RoleId, string? RoleKey);

    /// <summary>Checks a Google ID token and returns the verified email, or null when it is not valid.</summary>
    public interface IGoogleIdTokenValidator
    {
        Task<string?> ValidateAsync(string idToken, CancellationToken ct = default);
    }

    public sealed class GoogleIdTokenValidator(IOptions<GoogleSignInSettings> options, TimeProvider clock) : IGoogleIdTokenValidator, IscopedService
    {
        private static readonly string[] Issuers = ["https://accounts.google.com", "accounts.google.com"];
        private static readonly Dictionary<string, ConfigurationManager<OpenIdConnectConfiguration>> Managers = new();

        public async Task<string?> ValidateAsync(string idToken, CancellationToken ct = default)
        {
            var s = options.Value;
            if (!s.IsOn || string.IsNullOrWhiteSpace(idToken) || idToken.Length > 4096) return null;
            ConfigurationManager<OpenIdConnectConfiguration> manager;
            lock (Managers)
            {
                if (!Managers.TryGetValue(s.MetadataAddress, out manager!))
                    Managers[s.MetadataAddress] = manager = new(s.MetadataAddress, new OpenIdConnectConfigurationRetriever());
            }
            try
            {
                var config = await manager.GetConfigurationAsync(ct);
                var result = await new JwtSecurityTokenHandler().ValidateTokenAsync(idToken, new TokenValidationParameters
                {
                    ValidIssuers = Issuers,
                    ValidAudience = s.ClientId,
                    IssuerSigningKeys = config.SigningKeys,
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromMinutes(2),
                    LifetimeValidator = (nbf, exp, _, _) => exp is null || exp > clock.GetUtcNow().UtcDateTime.AddMinutes(-2)
                });
                if (!result.IsValid) return null;
                var claims = result.ClaimsIdentity.Claims;
                var email = claims.FirstOrDefault(c => c.Type is "email" or System.Security.Claims.ClaimTypes.Email)?.Value;
                var verified = claims.FirstOrDefault(c => c.Type == "email_verified")?.Value;
                return string.Equals(verified, "true", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(email)
                    ? email.Trim() : null;
            }
            catch (Exception ex) when (ex is SecurityTokenException or ArgumentException or InvalidOperationException or HttpRequestException)
            {
                return null;
            }
        }
    }

    public interface IGoogleSignInService
    {
        GoogleConfigResponse Config();
        Task<GoogleSignInResponse> SignIn(GoogleSignInRequest request, CancellationToken ct = default);
    }

    /// <summary>
    /// Sign-in with a Google account. Google proves the email; the email must already be the user name of an active account
    /// (the same key password sign-in uses). Nobody is created here, so signing in with Google never gives a role: Studio access
    /// still needs the StudioBuilder role (or a listed id) on that existing account.
    /// </summary>
    public sealed class GoogleSignInService(
        IGoogleIdTokenValidator validator,
        IUserRepository users,
        IProductRoleRepository roles,
        IUserTokenIssuer tokens,
        IOptions<GoogleSignInSettings> options,
        ILogger<GoogleSignInService> logger) : IGoogleSignInService, IscopedService
    {
        public GoogleConfigResponse Config() => options.Value.IsOn ? new(true, options.Value.ClientId) : new(false, null);

        public async Task<GoogleSignInResponse> SignIn(GoogleSignInRequest request, CancellationToken ct = default)
        {
            if (!options.Value.IsOn) throw new KeyNotFoundException("Google sign-in is not turned on.");
            var email = await validator.ValidateAsync(request.IdToken, ct)
                        ?? throw new UnauthorizedAccessException("Google could not confirm this sign-in. Try again.");
            // A user whose user name is the email, or an email an administrator linked to an account in settings.
            var user = await users.FindByLogin(email, null);
            if (user is null && options.Value.Links.FirstOrDefault(l =>
                    l.UserId > 0 && string.Equals(l.Email?.Trim(), email, StringComparison.OrdinalIgnoreCase)) is { } link)
                user = await users.FindByIdAsync(link.UserId, ct);
            if (user is null)
            {
                logger.LogInformation("Google sign-in for an email with no account.");
                throw new UnauthorizedAccessException("There is no account for this Google email. Ask an administrator to add it.");
            }
            if (!user.IsActive) throw new UnauthorizedAccessException("This account is not active.");
            var token = await tokens.Issue(user, email, user.PhoneNumber > 0 ? user.PhoneNumber : null, ct);
            var roleKey = user.RoleId > 0 ? (await roles.FindByIdAsync(user.RoleId, ct))?.RoleKey : null;
            return new GoogleSignInResponse(token.Token, token.RefreshToken, user.Id, user.RoleId, roleKey);
        }
    }
}

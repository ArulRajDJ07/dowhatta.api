using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using DoWhatta.API.Data.Repositories.Interface;
using DoWhatta.API.Features.User.Security;
using DoWhatta.API.Features.UserToken;
using DoWhatta.Platform.Core.DependencyInjection;
using DoWhatta.Platform.Entities;
using Microsoft.Extensions.Options;

namespace DoWhatta.API.Features.Onboarding
{
    public sealed class SendOtpRequest
    {
        /// <summary>Mobile number with country code, digits only, e.g. 919876543210.</summary>
        [Required] public long? PhoneNumber { get; set; }
    }

    public sealed record SendOtpResponse(int ExpiresInSeconds, int ResendAfterSeconds, string? DevelopmentCode);

    public sealed class VerifyOtpRequest
    {
        [Required] public long? PhoneNumber { get; set; }
        [Required] public string Code { get; set; } = string.Empty;
        /// <summary>Product the user signs up to; its owner organization gets the new user.</summary>
        [Required] public int? ProductId { get; set; }
        /// <summary>Needed only when the number has no account yet, e.g. "FieldPartner".</summary>
        public string? RoleKey { get; set; }
    }

    public sealed record VerifyOtpResponse(string Token, string RefreshToken, bool IsNewUser, int UserId, int RoleId, string? RoleKey);

    public interface IOnboardingService
    {
        Task<SendOtpResponse> SendOtp(SendOtpRequest request, string? clientIp = null, CancellationToken ct = default);
        Task<VerifyOtpResponse> VerifyOtp(VerifyOtpRequest request, CancellationToken ct = default);
    }

    /// <summary>
    /// Mobile sign-in and sign-up with a one-time code. A verified number that has an account is signed in; a new
    /// number is registered in the product's owner organization with the chosen role, which must be one of
    /// Onboarding:SelfRegistrationRoles and a role of that product. OTP users get a random password they never see.
    /// </summary>
    public sealed class OnboardingService(
        IOtpStore otps,
        IOtpSender sender,
        IUserRepository users,
        IProductRepository products,
        IProductRoleRepository roles,
        IUserPasswordService passwords,
        IUserTokenIssuer tokens,
        IOptions<OnboardingSettings> options,
        IOptions<TwilioSettings> twilio,
        IHostEnvironment environment) : IOnboardingService, IscopedService
    {
        private readonly OnboardingSettings _settings = options.Value;

        public async Task<SendOtpResponse> SendOtp(SendOtpRequest request, string? clientIp = null, CancellationToken ct = default)
        {
            var phone = Normalize(CheckPhone(request.PhoneNumber), twilio.Value.DefaultCountryCode);
            CheckCountry(phone, _settings.AllowedCountryCodes, twilio.Value.DefaultCountryCode);
            var code = await otps.Issue(phone, clientIp, ct);
            await sender.Send(phone, code, ct);
            var devCode = environment.IsDevelopment() && _settings.ReturnCodeInResponse ? code : null;
            return new SendOtpResponse(_settings.CodeLifetimeSeconds, _settings.ResendAfterSeconds, devCode);
        }

        public async Task<VerifyOtpResponse> VerifyOtp(VerifyOtpRequest request, CancellationToken ct = default)
        {
            var phone = Normalize(CheckPhone(request.PhoneNumber), twilio.Value.DefaultCountryCode);
            var product = await products.FindByIdAsync(request.ProductId ?? 0, ct)
                          ?? throw new KeyNotFoundException($"Product {request.ProductId} not found.");

            // Check everything that can fail before the code is used up, so a bad role doesn't waste it.
            // Accounts made before numbers were normalized may hold the 91-prefixed form; find them, but leave the row as it is.
            var user = await users.FindByLogin(null, phone)
                       ?? (long.TryParse(twilio.Value.DefaultCountryCode.TrimStart('+') + phone, out var withCode)
                           ? await users.FindByLogin(null, withCode) : null);
            if (user is { IsActive: false })
                throw new UnauthorizedAccessException("This account is not active.");
            var role = user is null ? await PickSelfRegistrationRole(product.Id, request.RoleKey, ct) : null;

            switch (await otps.Verify(phone, request.Code, ct))
            {
                case OtpCheck.Valid: break;
                case OtpCheck.Invalid: throw new UnauthorizedAccessException("The code is wrong.");
                case OtpCheck.TooManyAttempts: throw new UnauthorizedAccessException("Too many wrong codes. Ask for a new code.");
                default: throw new UnauthorizedAccessException("The code has expired. Ask for a new code.");
            }

            var isNew = user is null;
            if (user is null)
            {
                user = new UserDetail
                {
                    OrganizationID = product.OrganizationID,
                    UserName = phone.ToString(),
                    PhoneNumber = phone,
                    RoleId = role!.Id,
                    Verifcation = "otp",
                    IsActive = true
                };
                user.Password = passwords.Hash(user, Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)));
                user = await users.AddAsync(user, ct);
            }

            var token = await tokens.Issue(user, null, phone, ct);
            var roleKey = user.RoleId > 0 ? (await roles.FindByIdAsync(user.RoleId, ct))?.RoleKey : null;
            return new VerifyOtpResponse(token.Token, token.RefreshToken, isNew, user.Id, user.RoleId, roleKey);
        }

        private async Task<ProductRole> PickSelfRegistrationRole(int productId, string? roleKey, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(roleKey))
                throw new ValidationException("This number has no account yet. Choose a role (roleKey) to sign up.");
            if (!_settings.SelfRegistrationRoles.Contains(roleKey.Trim(), StringComparer.OrdinalIgnoreCase))
                throw new ValidationException($"Role '{roleKey}' can't be chosen at sign-up.");
            var role = (await roles.ListByProduct(productId, ct))
                .FirstOrDefault(r => string.Equals(r.RoleKey, roleKey.Trim(), StringComparison.OrdinalIgnoreCase));
            return role ?? throw new ValidationException($"Product {productId} has no role '{roleKey}'.");
        }

        /// <summary>
        /// Only numbers from allowed countries get a text (default +91 only), so a public form can't be used to send
        /// SMS abroad at higher prices. 10-digit numbers count as the default country; Indian mobiles start 6-9.
        /// </summary>
        public static void CheckCountry(long phone, IReadOnlyCollection<string> allowed, string defaultCountryCode)
        {
            var digits = phone.ToString();
            var codes = allowed.Select(c => c.Trim().TrimStart('+')).Where(c => c.Length > 0).ToList();
            string? country; string national;
            if (digits.Length == 10) { country = defaultCountryCode.TrimStart('+'); national = digits; }
            else
            {
                country = codes.OrderByDescending(c => c.Length).FirstOrDefault(c => digits.StartsWith(c));
                national = country is null ? digits : digits[country.Length..];
            }
            if (country is null || !codes.Contains(country))
                throw new ValidationException($"Codes can only be sent to numbers from: {string.Join(", ", codes.Select(c => "+" + c))}.");
            if (country == "91" && (national.Length != 10 || national[0] < '6'))
                throw new ValidationException("Enter a valid 10-digit Indian mobile number.");
        }

        /// <summary>
        /// One form per person: 919876543210 (also +91..., which parses to the same digits) becomes 9876543210.
        /// A leading 0 is dropped by the number type already. Other countries' numbers are left as they are.
        /// </summary>
        public static long Normalize(long phone, string defaultCountryCode)
        {
            var cc = defaultCountryCode.Trim().TrimStart('+');
            var digits = phone.ToString();
            return cc.Length > 0 && digits.Length == cc.Length + 10 && digits.StartsWith(cc) ? long.Parse(digits[cc.Length..]) : phone;
        }

        private static long CheckPhone(long? phone)
        {
            if (phone is null || phone < 1_000_000 || phone > 999_999_999_999_999)
                throw new ValidationException("Phone number must be 7 to 15 digits, with country code.");
            return phone.Value;
        }
    }
}

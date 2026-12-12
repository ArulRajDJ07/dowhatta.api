using System.Security.Claims;

namespace DoWhatta.API.Product.Apps.Konnet.Features.Home
{
    /// <summary>
    /// Who is calling, as the Konnet endpoints need it: the mobile number from the token (OTP and phone sign-in put it
    /// there) and the role keys. Konnet has no user id on its partner rows yet, so "mine" is found by mobile number:
    /// a field partner by FieldPartner.MobileNumber, an apartment partner by Apartments.ContactNumber, a brand partner
    /// by Brand.Phone. Numbers are compared on their last 10 digits, so "919876543210" and "98765 43210" match.
    /// </summary>
    public sealed class KonnetCaller
    {
        public const string Admin = "Admin";
        public const string FieldPartner = "FieldPartner";
        public const string ApartmentPartner = "ApartmentPartner";
        public const string BrandPartner = "BrandPartner";

        private readonly HashSet<string> _roles;

        private KonnetCaller(string? mobile, IEnumerable<string> roles)
        {
            Mobile = PhoneKey(mobile);
            _roles = new HashSet<string>(roles, StringComparer.OrdinalIgnoreCase);
        }

        public static KonnetCaller From(ClaimsPrincipal user) =>
            new(user.FindFirstValue(ClaimTypes.MobilePhone),
                user.FindAll(ClaimTypes.Role).Concat(user.FindAll("role")).Select(c => c.Value).Where(v => !string.IsNullOrWhiteSpace(v)));

        /// <summary>The caller's mobile number as a match key (last 10 digits). Null when the token has none.</summary>
        public string? Mobile { get; }

        public bool Is(string roleKey) => _roles.Contains(roleKey);

        public bool IsAdmin => Is(Admin);

        public bool IsMine(string? phone) => Mobile is not null && PhoneKey(phone) == Mobile;

        /// <summary>Digits only, last 10 kept. Null when fewer than 7 digits.</summary>
        public static string? PhoneKey(string? phone)
        {
            if (string.IsNullOrWhiteSpace(phone)) return null;
            var digits = new string(phone.Where(char.IsDigit).ToArray());
            if (digits.Length < 7) return null;
            return digits.Length > 10 ? digits[^10..] : digits;
        }
    }
}

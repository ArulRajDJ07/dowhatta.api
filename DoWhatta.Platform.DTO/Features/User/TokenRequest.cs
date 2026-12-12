namespace DoWhatta.Platform.DTO.Features.User.Models
{
    public class TokenRequest
    {
        public string? Email { get; set; }
        public long? PhoneNumber { get; set; }
        public string Password { get; set; } = default!;
    }

    public class TokenResponse
    {
        public string Token { get; set; }
        public string RefreshToken { get; set; }
    }

    /// <summary>
    /// Body of api/platform/User/RefreshToken and RevokeToken. Send the refresh token from the last sign-in or refresh.
    /// </summary>
    public class RefreshTokenRequest
    {
        public string? RefreshToken { get; set; }

        /// <summary>Old clients sent the password login again. Accepted on RefreshToken until the web app sends refresh tokens.</summary>
        [Obsolete("Send RefreshToken instead.")]
        public string? Email { get; set; }

        [Obsolete("Send RefreshToken instead.")]
        public long? PhoneNumber { get; set; }

        [Obsolete("Send RefreshToken instead.")]
        public string? Password { get; set; }
    }
}

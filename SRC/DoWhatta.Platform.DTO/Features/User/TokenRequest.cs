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
}

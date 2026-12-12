namespace DoWhatta.Platform.Entities
{
    /// <summary>
    /// A refresh token issued with an access token at sign-in (password or OTP) or at refresh. Only a SHA-256 hash of
    /// the token is stored. A token is used once: refreshing revokes it and issues a new one (rotation), recorded in
    /// <see cref="ReplacedByTokenId"/>. Presenting a rotated token again is treated as theft and revokes every live
    /// token of the user.
    /// </summary>
    public class UserRefreshToken : BaseEntity
    {
        public int UserId { get; set; }

        /// <summary>Hex SHA-256 of the token string the client holds.</summary>
        public string TokenHash { get; set; } = string.Empty;

        public DateTimeOffset ExpiresAt { get; set; }

        public DateTimeOffset? RevokedAt { get; set; }

        /// <summary>Why it was revoked: rotated, logout, reuse, inactive.</summary>
        public string? RevokedReason { get; set; }

        /// <summary>The token issued when this one was rotated.</summary>
        public int? ReplacedByTokenId { get; set; }
    }
}

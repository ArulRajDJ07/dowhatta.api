using DoWhatta.Platform.Core.DependencyInjection;
using DoWhatta.Platform.Entities;
using Microsoft.AspNetCore.Identity;

namespace DoWhatta.API.Features.User.Security
{
    public enum PasswordCheck { Failed, Success, SuccessRehashNeeded }

    public interface IUserPasswordService
    {
        string Hash(UserDetail user, string password);
        PasswordCheck Verify(UserDetail user, string providedPassword);
    }

    /// <summary>
    /// ASP.NET Core Identity's PasswordHasher (PBKDF2). Rows saved before hashing still hold the plain password;
    /// they are recognised and accepted once, and the caller re-hashes them (<see cref="PasswordCheck.SuccessRehashNeeded"/>).
    /// </summary>
    public sealed class UserPasswordService : IUserPasswordService, IscopedService
    {
        private readonly PasswordHasher<UserDetail> _hasher = new();

        public string Hash(UserDetail user, string password) => _hasher.HashPassword(user, password);

        public PasswordCheck Verify(UserDetail user, string providedPassword)
        {
            if (string.IsNullOrEmpty(user.Password) || string.IsNullOrEmpty(providedPassword)) return PasswordCheck.Failed;

            if (!LooksHashed(user.Password))
                return FixedTimeEquals(user.Password, providedPassword) ? PasswordCheck.SuccessRehashNeeded : PasswordCheck.Failed;

            return _hasher.VerifyHashedPassword(user, user.Password, providedPassword) switch
            {
                PasswordVerificationResult.Success => PasswordCheck.Success,
                PasswordVerificationResult.SuccessRehashNeeded => PasswordCheck.SuccessRehashNeeded,
                _ => PasswordCheck.Failed
            };
        }

        // Identity v3 hashes are base64 of a payload starting with format marker 0x01 (v2: 0x00), at least 49 bytes.
        private static bool LooksHashed(string stored)
        {
            if (stored.Length < 60) return false;
            var buffer = new byte[stored.Length];
            if (!Convert.TryFromBase64String(stored, buffer, out var length) || length < 49) return false;
            return buffer[0] is 0x00 or 0x01;
        }

        private static bool FixedTimeEquals(string a, string b) =>
            System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(
                System.Text.Encoding.UTF8.GetBytes(a), System.Text.Encoding.UTF8.GetBytes(b));
    }
}

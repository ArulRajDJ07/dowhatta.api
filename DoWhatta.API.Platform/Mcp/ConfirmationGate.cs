// Same as DoWhatta.API.Product/Mcp/ConfirmationGate.cs (the two APIs share no assembly that references Data Protection); keep them in step.
using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.DataProtection;

namespace DoWhatta.API.Mcp
{
    public enum ConfirmationResult { Ok, Invalid, OtherSignIn, ValuesChanged, AlreadyUsed }

    /// <summary>Remembers which confirmations were used, until they expire. Atomic: of two calls with the same token only one gets true.</summary>
    public interface IUsedConfirmations
    {
        bool TryMarkUsed(string tokenHash, DateTimeOffset expires);
    }

    /// <summary>
    /// In memory, per instance. With more than one instance a token used on one can be used once more on another before it expires;
    /// a restart also forgets. Replace this registration with a shared store (distributed cache or table) to close that.
    /// </summary>
    public sealed class InMemoryUsedConfirmations(TimeProvider? time = null) : IUsedConfirmations
    {
        private readonly TimeProvider _time = time ?? TimeProvider.System;
        private readonly ConcurrentDictionary<string, DateTimeOffset> _used = new();
        private DateTimeOffset _nextPurge = DateTimeOffset.MinValue;

        public bool TryMarkUsed(string tokenHash, DateTimeOffset expires)
        {
            var now = _time.GetUtcNow();
            if (now >= _nextPurge)
            {
                _nextPurge = now.AddMinutes(1);
                foreach (var kv in _used.Where(kv => kv.Value <= now).ToList()) _used.TryRemove(kv);
            }
            return _used.TryAdd(tokenHash, expires);       // atomic
        }
    }

    /// <summary>
    /// The preview-then-confirm step of a change. A token is protected (tamper-proof, time-limited), names the sign-in and the exact values,
    /// and works once: it is spent when it is redeemed, before anything is sent, so two calls at the same moment cannot both pass.
    /// A failed send does not give it back, because after a timeout or a 500 nobody knows whether the change happened; the agent must preview again
    /// (and check the list) instead of repeating a possible duplicate.
    /// </summary>
    public sealed class ConfirmationGate(IDataProtectionProvider dataProtection, IUsedConfirmations used)
    {
        private ITimeLimitedDataProtector Protector() => dataProtection.CreateProtector("DoWhatta.Platform.Mcp.Confirmation.v2").ToTimeLimitedDataProtector();

        public (string Token, DateTimeOffset Expires) Issue(string signIn, string tool, string values, TimeSpan life)
        {
            var expires = DateTimeOffset.UtcNow.Add(life);
            return (Protector().Protect($"{signIn}\n{tool}\n{Hash(values)}", expires), expires);
        }

        public ConfirmationResult Redeem(string token, string signIn, string tool, string values)
        {
            string payload;
            DateTimeOffset expires;
            try { payload = Protector().Unprotect(token, out expires); }
            catch (CryptographicException) { return ConfirmationResult.Invalid; }      // forged, damaged or expired

            var parts = payload.Split('\n');
            if (parts.Length != 3) return ConfirmationResult.Invalid;
            // Someone else's token, or the wrong values, is refused without spending it.
            if (!string.Equals(parts[0], signIn, StringComparison.Ordinal)) return ConfirmationResult.OtherSignIn;
            if (!string.Equals(parts[1], tool, StringComparison.Ordinal) || !string.Equals(parts[2], Hash(values), StringComparison.Ordinal))
                return ConfirmationResult.ValuesChanged;
            return used.TryMarkUsed(Hash(token), expires) ? ConfirmationResult.Ok : ConfirmationResult.AlreadyUsed;
        }

        public static string Message(ConfirmationResult r) => r switch
        {
            ConfirmationResult.OtherSignIn => "This confirmation belongs to another sign-in, so nothing was sent. Preview again with this user's own session and ask them to confirm.",
            ConfirmationResult.ValuesChanged => "The values changed since the preview. Preview again and ask the user to confirm.",
            ConfirmationResult.AlreadyUsed => "This confirmation was already used, so nothing was sent again. If the user really wants it a second time, preview again; first check that the first one did not already go through.",
            _ => "The confirmation is expired or not valid. Preview again and ask the user to confirm."
        };

        private static string Hash(string text) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
    }
}

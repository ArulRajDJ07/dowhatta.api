using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using DoWhatta.Platform.Core.DependencyInjection;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Options;

namespace DoWhatta.API.Features.Onboarding
{
    public enum OtpCheck { Valid, Invalid, Expired, TooManyAttempts }

    public interface IOtpStore
    {
        /// <summary>Creates and stores a new code for the number. Throws <see cref="OtpRateLimitException"/> when sent too often.</summary>
        Task<string> Issue(long phoneNumber, string? clientIp = null, CancellationToken ct = default);

        /// <summary>Checks a code; a valid code is used up.</summary>
        Task<OtpCheck> Verify(long phoneNumber, string code, CancellationToken ct = default);
    }

    public sealed class OtpRateLimitException(string message, int retryAfterSeconds) : Exception(message)
    {
        public int RetryAfterSeconds { get; } = retryAfterSeconds;
    }

    /// <summary>
    /// Keeps codes in IDistributedCache (in-memory by default, so codes are lost on restart and not shared between
    /// instances; register Redis to scale out). Only a SHA-256 hash of the code is stored.
    /// </summary>
    public sealed class OtpStore(IDistributedCache cache, IOptions<OnboardingSettings> options, TimeProvider clock) : IOtpStore, IscopedService
    {
        private readonly OnboardingSettings _settings = options.Value;

        private sealed record Entry(string Hash, DateTimeOffset ExpiresAt, int Attempts);
        private sealed record SendLog(List<DateTimeOffset> SentAt);

        public async Task<string> Issue(long phoneNumber, string? clientIp = null, CancellationToken ct = default)
        {
            var now = clock.GetUtcNow();

            // Cost guards first: they cap what a public form can spend, whatever numbers are tried.
            var ipLog = string.IsNullOrEmpty(clientIp) || _settings.MaxSendsPerIpPerHour <= 0
                ? null : await Read<SendLog>(IpKey(clientIp), ct) ?? new SendLog(new());
            if (ipLog is not null)
            {
                ipLog.SentAt.RemoveAll(t => t < now.AddHours(-1));
                if (ipLog.SentAt.Count >= _settings.MaxSendsPerIpPerHour)
                {
                    var wait = Math.Max(1, (int)Math.Ceiling((ipLog.SentAt.Min().AddHours(1) - now).TotalSeconds));
                    throw new OtpRateLimitException($"Too many codes requested from this connection. Try again in {wait} seconds.", wait);
                }
            }
            var dayKey = DayKey(now);
            var sentToday = _settings.DailySendCap > 0 ? int.TryParse(await cache.GetStringAsync(dayKey, ct), out var n) ? n : 0 : 0;
            if (_settings.DailySendCap > 0 && sentToday >= _settings.DailySendCap)
            {
                var wait = Math.Max(1, (int)Math.Ceiling((now.UtcDateTime.Date.AddDays(1) - now.UtcDateTime).TotalSeconds));
                throw new OtpRateLimitException("Codes are paused for today. Try again tomorrow.", wait);
            }
            var log = await Read<SendLog>(SendKey(phoneNumber), ct) ?? new SendLog(new());
            log.SentAt.RemoveAll(t => t < now.AddHours(-1));

            if (log.SentAt.Count > 0)
            {
                var wait = (int)Math.Ceiling((log.SentAt.Max().AddSeconds(_settings.ResendAfterSeconds) - now).TotalSeconds);
                if (wait > 0) throw new OtpRateLimitException($"Wait {wait} seconds before asking for another code.", wait);
            }
            if (log.SentAt.Count >= _settings.MaxSendsPerHour)
            {
                var wait = (int)Math.Ceiling((log.SentAt.Min().AddHours(1) - now).TotalSeconds);
                throw new OtpRateLimitException($"Too many codes sent to this number. Try again in {Math.Max(wait, 1)} seconds.", Math.Max(wait, 1));
            }

            var code = RandomNumberGenerator.GetInt32(0, (int)Math.Pow(10, _settings.CodeLength)).ToString(new string('0', _settings.CodeLength));
            var expires = now.AddSeconds(_settings.CodeLifetimeSeconds);
            await Write(CodeKey(phoneNumber), new Entry(Hash(phoneNumber, code), expires, 0), expires, ct);

            log.SentAt.Add(now);
            await Write(SendKey(phoneNumber), log, now.AddHours(1), ct);
            if (ipLog is not null)
            {
                ipLog.SentAt.Add(now);
                await Write(IpKey(clientIp!), ipLog, now.AddHours(1), ct);
            }
            if (_settings.DailySendCap > 0)
                await cache.SetStringAsync(dayKey, (sentToday + 1).ToString(),
                    new DistributedCacheEntryOptions { AbsoluteExpiration = now.AddDays(1) }, ct);
            return code;
        }

        public async Task<OtpCheck> Verify(long phoneNumber, string code, CancellationToken ct = default)
        {
            var key = CodeKey(phoneNumber);
            var entry = await Read<Entry>(key, ct);
            var now = clock.GetUtcNow();
            if (entry is null || entry.ExpiresAt <= now) return OtpCheck.Expired;
            if (entry.Attempts >= _settings.MaxAttempts) return OtpCheck.TooManyAttempts;

            var ok = CryptographicOperations.FixedTimeEquals(
                Encoding.ASCII.GetBytes(entry.Hash), Encoding.ASCII.GetBytes(Hash(phoneNumber, (code ?? string.Empty).Trim())));
            if (ok)
            {
                await cache.RemoveAsync(key, ct);
                return OtpCheck.Valid;
            }

            var next = entry with { Attempts = entry.Attempts + 1 };
            await Write(key, next, entry.ExpiresAt, ct);
            return next.Attempts >= _settings.MaxAttempts ? OtpCheck.TooManyAttempts : OtpCheck.Invalid;
        }

        private static string CodeKey(long phone) => $"otp:code:{phone}";
        private static string SendKey(long phone) => $"otp:sent:{phone}";
        private static string IpKey(string ip) => $"otp:ip:{ip}";
        private static string DayKey(DateTimeOffset now) => $"otp:day:{now.UtcDateTime:yyyyMMdd}";

        private static string Hash(long phone, string code) =>
            Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{phone}:{code}")));

        private async Task<T?> Read<T>(string key, CancellationToken ct) where T : class
        {
            var json = await cache.GetStringAsync(key, ct);
            return json is null ? null : JsonSerializer.Deserialize<T>(json);
        }

        private Task Write<T>(string key, T value, DateTimeOffset expires, CancellationToken ct) =>
            cache.SetStringAsync(key, JsonSerializer.Serialize(value), new DistributedCacheEntryOptions { AbsoluteExpiration = expires }, ct);
    }
}


namespace DoWhatta.API.Features.Onboarding
{
    /// <summary>Delivers a one-time code. Replace the default with an SMS provider's implementation.</summary>
    public interface IOtpSender
    {
        Task Send(long phoneNumber, string code, CancellationToken ct = default);
    }

    /// <summary>
    /// Placeholder until an SMS provider is chosen: logs that a code was sent, without the code itself.
    /// In Development, Onboarding:ReturnCodeInResponse returns the code to the caller instead.
    /// </summary>
    public sealed class LoggingOtpSender(ILogger<LoggingOtpSender> logger) : IOtpSender
    {
        public Task Send(long phoneNumber, string code, CancellationToken ct = default)
        {
            var masked = phoneNumber.ToString() is { Length: > 4 } s ? new string('*', s.Length - 4) + s[^4..] : "****";
            logger.LogInformation("OTP issued for {Phone}. No SMS provider is configured, so it was not delivered.", masked);
            return Task.CompletedTask;
        }
    }
}

using System.Net.Http.Headers;
using System.Text;
using Microsoft.Extensions.Options;

namespace DoWhatta.API.Features.Onboarding
{
    /// <summary>"Twilio" section of appsettings. Secrets (AuthToken) come from Key Vault / environment, never the repo.</summary>
    public sealed class TwilioSettings
    {
        public const string SectionName = "Twilio";

        /// <summary>Twilio account SID (starts with AC). Empty: Twilio is off and codes are only logged.</summary>
        public string AccountSid { get; set; } = "";

        /// <summary>Key Vault secret "Twilio--AuthToken". Never put it in appsettings.json.</summary>
        public string AuthToken { get; set; } = "";

        /// <summary>Preferred: a Messaging Service SID (starts with MG). It owns the sender pool and the India sender.</summary>
        public string MessagingServiceSid { get; set; } = "";

        /// <summary>Used only when MessagingServiceSid is empty: a Twilio number or approved alphanumeric sender ID.</summary>
        public string From { get; set; } = "";

        /// <summary>Prefixed to 10-digit national numbers (the web sends these). 91 = India.</summary>
        public string DefaultCountryCode { get; set; } = "91";

        /// <summary>
        /// SMS text; {code} and {minutes} are replaced. For India with a DLT-registered sender, this must match the
        /// registered template word for word.
        /// </summary>
        public string MessageTemplate { get; set; } = "{code} is your DoWhatta verification code. It is valid for {minutes} minutes.";

        public bool IsConfigured =>
            !string.IsNullOrWhiteSpace(AccountSid) && !string.IsNullOrWhiteSpace(AuthToken) &&
            (!string.IsNullOrWhiteSpace(MessagingServiceSid) || !string.IsNullOrWhiteSpace(From));
    }

    /// <summary>Sends the OTP as an SMS through Twilio's Messages REST API (no SDK needed).</summary>
    public sealed class TwilioOtpSender(
        HttpClient http,
        IOptions<TwilioSettings> twilio,
        IOptions<OnboardingSettings> onboarding,
        ILogger<TwilioOtpSender> logger) : IOtpSender
    {
        private readonly TwilioSettings _t = twilio.Value;

        public async Task Send(long phoneNumber, string code, CancellationToken ct = default)
        {
            var to = ToE164(phoneNumber, _t.DefaultCountryCode);
            var minutes = Math.Max(1, onboarding.Value.CodeLifetimeSeconds / 60);
            var body = _t.MessageTemplate.Replace("{code}", code).Replace("{minutes}", minutes.ToString());

            var form = new List<KeyValuePair<string, string>> { new("To", to), new("Body", body) };
            form.Add(!string.IsNullOrWhiteSpace(_t.MessagingServiceSid)
                ? new("MessagingServiceSid", _t.MessagingServiceSid)
                : new("From", _t.From));

            using var req = new HttpRequestMessage(HttpMethod.Post,
                $"https://api.twilio.com/2010-04-01/Accounts/{_t.AccountSid}/Messages.json")
            { Content = new FormUrlEncodedContent(form) };
            req.Headers.Authorization = new AuthenticationHeaderValue("Basic",
                Convert.ToBase64String(Encoding.ASCII.GetBytes($"{_t.AccountSid}:{_t.AuthToken}")));

            using var res = await http.SendAsync(req, ct);
            if (!res.IsSuccessStatusCode)
            {
                // Twilio's error JSON has a code and message, never our OTP; the body is safe to log.
                var err = await res.Content.ReadAsStringAsync(ct);
                logger.LogError("Twilio rejected the OTP SMS for {Phone}: {Status} {Error}", Mask(to), (int)res.StatusCode, err);
                throw new InvalidOperationException("The code could not be sent. Try again shortly.");
            }
            logger.LogInformation("OTP SMS handed to Twilio for {Phone}.", Mask(to));
        }

        /// <summary>10-digit national numbers get the default country code; longer numbers already carry theirs.</summary>
        public static string ToE164(long phone, string defaultCountryCode)
        {
            var s = phone.ToString();
            return "+" + (s.Length == 10 ? defaultCountryCode.TrimStart('+') + s : s);
        }

        private static string Mask(string e164) =>
            e164.Length > 4 ? new string('*', e164.Length - 4) + e164[^4..] : "****";
    }
}

namespace DoWhatta.API.Features.Onboarding
{
    public static class OtpSenderRegistration
    {
        /// <summary>Twilio when fully configured, otherwise the log-only sender so local runs work without it.</summary>
        public static IServiceCollection AddOtpSender(IServiceCollection services, IConfiguration config, bool isDevelopment)
        {
            var section = config.GetSection(TwilioSettings.SectionName);
            services.Configure<TwilioSettings>(section);
            // Sms:Provider picks the sender: "Twilio" (default) or "Log" (log only). Add a provider by adding an IOtpSender and a case here.
            var provider = config["Sms:Provider"] ?? "Twilio";
            if (!provider.Equals("Log", StringComparison.OrdinalIgnoreCase) && section.Get<TwilioSettings>()?.IsConfigured == true)
            {
                services.AddHttpClient<IOtpSender, TwilioOtpSender>(c => c.Timeout = TimeSpan.FromSeconds(15));
            }
            else
            {
                if (!isDevelopment)
                    Console.WriteLine("WARNING: Twilio is not configured; OTP codes will NOT be delivered by SMS.");
                services.AddScoped<IOtpSender, LoggingOtpSender>();
            }
            return services;
        }
    }
}

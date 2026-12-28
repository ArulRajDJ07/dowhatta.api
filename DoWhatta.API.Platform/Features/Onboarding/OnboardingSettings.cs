namespace DoWhatta.API.Features.Onboarding
{
    /// <summary>"Onboarding" section of appsettings.</summary>
    public sealed class OnboardingSettings
    {
        public const string SectionName = "Onboarding";

        public int CodeLength { get; set; } = 6;

        /// <summary>How long a sent code stays valid.</summary>
        public int CodeLifetimeSeconds { get; set; } = 300;

        /// <summary>Minimum wait before another code can be sent to the same number.</summary>
        public int ResendAfterSeconds { get; set; } = 30;

        /// <summary>Codes one number can be sent per hour.</summary>
        public int MaxSendsPerHour { get; set; } = 5;

        /// <summary>Wrong guesses allowed per code; after that a new code is needed.</summary>
        public int MaxAttempts { get; set; } = 5;

        /// <summary>
        /// Role keys a new user may pick when signing up, e.g. FieldPartner. Any other role (Admin) can only be given
        /// by someone already signed in. Empty: sign-up is closed and OTP only signs existing users in.
        /// </summary>
        public List<string> SelfRegistrationRoles { get; set; } = new();

        /// <summary>Codes one client IP address can request per hour. Cost guard: a public form can otherwise be used to run up SMS charges. 0 turns it off.</summary>
        public int MaxSendsPerIpPerHour { get; set; } = 30;

        /// <summary>Codes sent in total per UTC day, across all numbers. A circuit breaker on SMS spend. 0 turns it off.</summary>
        public int DailySendCap { get; set; } = 1000;

        /// <summary>Country calling codes that may receive a code. Default: India only. 10-digit numbers count as Twilio:DefaultCountryCode.</summary>
        public List<string> AllowedCountryCodes { get; set; } = new() { "91" };

        /// <summary>
        /// Development only: return the code in the send response, for testing without an SMS provider.
        /// Ignored outside the Development environment.
        /// </summary>
        public bool ReturnCodeInResponse { get; set; }
    }
}

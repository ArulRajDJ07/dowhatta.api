namespace DoWhatta.API.Studio.AiBuilder
{
    /// <summary>
    /// Configuration section "AiBuilder". The API key belongs in Key Vault as secret "AiBuilder--ApiKey"
    /// (or env AiBuilder__ApiKey), never in appsettings. Without a key, drafts can still be written by hand.
    /// </summary>
    public sealed class AiBuilderSettings
    {
        public const string SectionName = "AiBuilder";

        public string? ApiKey { get; set; }

        /// <summary>
        /// "Claude" (default) uses the model and needs <see cref="ApiKey"/>. "StandIn" plays a fixed Site Visits conversation with no
        /// model, for building and trying Studio without a key. It is ignored in Production.
        /// </summary>
        public string Provider { get; set; } = "Claude";

        /// <summary>Design chat messages one person may send an hour (per API instance).</summary>
        public int ChatMessagesPerHour { get; set; } = 60;

        public string Model { get; set; } = "claude-opus-5-5";

        /// <summary>low, medium, high, xhigh or max. Opus 5.5 defaults to medium; drafts use high.</summary>
        public string Effort { get; set; } = "high";

        public int MaxTokens { get; set; } = 16000;

        /// <summary>Times validation problems go back to the model before the draft is kept as it is.</summary>
        public int MaxFixRounds { get; set; } = 2;

        /// <summary>Upper bound on model calls for one draft, tool turns included.</summary>
        public int MaxModelCalls { get; set; } = 12;

        /// <summary>Most items one draft may hold.</summary>
        public int MaxItems { get; set; } = 60;
    }
}

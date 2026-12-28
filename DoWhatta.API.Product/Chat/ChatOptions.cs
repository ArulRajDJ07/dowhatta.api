namespace DoWhatta.API.Product.Chat
{
    /// <summary>
    /// Settings of the chat assistant (section "Chat"). Whether a product shows the assistant is metadata (the snapshot's appSettings.chat, from the
    /// "app" key of Product.WorkflowJson); these settings are the server's: which model, with which key, and the limits.
    /// The model is only ever called from here, never from the browser, and the key is read from configuration (user-secrets or Key Vault as "Chat--ApiKey").
    /// </summary>
    public sealed class ChatOptions
    {
        public const string SectionName = "Chat";

        /// <summary>Turns the chat endpoints on. Off by default. It needs the MCP tool services, which it registers itself.</summary>
        public bool Enabled { get; set; }

        /// <summary>"Anthropic" (default) or "Fake" (a scripted model for tests and screenshots; never for real users).</summary>
        public string Provider { get; set; } = "Anthropic";

        public string? ApiKey { get; set; }

        /// <summary>Model id. Haiku is fast and cheap enough for this job; change it here without touching code.</summary>
        public string Model { get; set; } = "claude-haiku-5-5";

        /// <summary>Longest answer of one model call, in tokens.</summary>
        public int MaxTokens { get; set; } = 1024;

        /// <summary>Model calls in one user message (each tool round is one call).</summary>
        public int MaxModelCalls { get; set; } = 6;

        /// <summary>Messages one user may send in an hour. The next one is answered politely, not run.</summary>
        public int MaxMessagesPerHour { get; set; } = 30;

        /// <summary>Earlier messages of the conversation kept (the browser sends them back each time; only text is accepted).</summary>
        public int MaxHistoryMessages { get; set; } = 20;

        public int MaxMessageChars { get; set; } = 2000;

        public int TimeoutSeconds { get; set; } = 60;
    }
}

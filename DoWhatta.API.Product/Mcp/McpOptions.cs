namespace DoWhatta.API.Product.Mcp
{
    /// <summary>
    /// Settings of the MCP endpoint of the Product API (section "Mcp"). The endpoint is off unless <see cref="Enabled"/> is true.
    /// </summary>
    public sealed class McpOptions
    {
        public const string SectionName = "Mcp";

        /// <summary>Turns the MCP endpoint on. Off by default: nothing is mapped and no tool is offered.</summary>
        public bool Enabled { get; set; }

        /// <summary>Route of the MCP endpoint (Streamable HTTP).</summary>
        public string Path { get; set; } = "/mcp";

        /// <summary>
        /// Address the tools use to call this API again with the caller's own token, e.g. "http://localhost:5000". Never taken from the
        /// request, so a forged Host header cannot send the token elsewhere. When empty, the first address the server listens on is used.
        /// </summary>
        public string? InternalBaseUrl { get; set; }

        /// <summary>Minutes a confirmation stays valid after the preview of a change.</summary>
        public int ConfirmationMinutes { get; set; } = 5;

        /// <summary>Longest answer, in characters, a tool returns to the model; longer answers are cut and say so.</summary>
        public int MaxResponseChars { get; set; } = 20000;

        /// <summary>
        /// Page keys (e.g. "tasks", "apartments/add") the tools may be made from. Empty: every page the caller's roles allow.
        /// Use it to roll out one area at a time.
        /// </summary>
        public List<string> AllowedPages { get; set; } = new();

        /// <summary>
        /// Pages with no role attached are open to every signed-in user in the app. The agent is not given them unless this is true.
        /// </summary>
        public bool IncludeOpenPages { get; set; }
    }
}

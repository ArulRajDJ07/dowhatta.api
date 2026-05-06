namespace DoWhatta.Platform.Builder.Output.Writers
{
    public sealed class AzureDevOpsGitWriterOptions
    {
        public bool Enabled { get; set; }
        public string Organization { get; set; } = string.Empty; // e.g. "myorg"
        public string Project { get; set; } = string.Empty;      // e.g. "DoWhatta"
        public string Repository { get; set; } = string.Empty;   // repo name or id
        public string Branch { get; set; } = "main";
        public string Pat { get; set; } = string.Empty;
        public string CommitMessage { get; set; } = "DoWhatta codegen";
    }
}

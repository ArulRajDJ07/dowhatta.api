namespace DoWhatta.API.Studio.Publishing.Validation
{
    /// <summary>Configuration section "Publishing".</summary>
    public sealed class PublishSettings
    {
        public const string SectionName = "Publishing";

        /// <summary>When true, warnings block publish as well as errors. Default false.</summary>
        public bool WarningsAsErrors { get; set; }

        /// <summary>Oldest runtime version that can run snapshots published now; written into each manifest. Default "1.0".</summary>
        public string MinRuntimeVersion { get; set; } = "1.0";
    }
}

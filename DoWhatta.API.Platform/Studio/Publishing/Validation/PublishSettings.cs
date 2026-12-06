namespace DoWhatta.API.Studio.Publishing.Validation
{
    /// <summary>Configuration section "Publishing".</summary>
    public sealed class PublishSettings
    {
        public const string SectionName = "Publishing";

        /// <summary>When true, warnings block publish as well as errors. Default false.</summary>
        public bool WarningsAsErrors { get; set; }
    }
}

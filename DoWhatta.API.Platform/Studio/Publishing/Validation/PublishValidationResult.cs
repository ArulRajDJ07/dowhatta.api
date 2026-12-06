namespace DoWhatta.API.Studio.Publishing.Validation
{
    /// <summary>One problem found before publish. <see cref="Path"/> names the row, e.g. "feature:12" or "menu:7".</summary>
    public sealed record PublishIssue(string Code, string Path, string Message);

    public sealed class PublishValidationResult
    {
        public int ProductId { get; init; }

        /// <summary>Blocking problems: publish is refused while any exist.</summary>
        public List<PublishIssue> Errors { get; } = new();

        /// <summary>Allowed, but the runtime falls back to a default. Blocking when Publishing:WarningsAsErrors is true.</summary>
        public List<PublishIssue> Warnings { get; } = new();

        public bool IsValid => Errors.Count == 0;
    }

    /// <summary>Thrown by publish when validation finds blocking problems; the controller returns it as 400.</summary>
    public sealed class PublishValidationException(PublishValidationResult result)
        : Exception($"Publish of product {result.ProductId} blocked by {result.Errors.Count} validation error(s).")
    {
        public PublishValidationResult Result { get; } = result;
    }
}

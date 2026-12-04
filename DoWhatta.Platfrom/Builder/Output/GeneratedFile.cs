using System;

namespace DoWhatta.Platform.Builder.Output
{
    public sealed record GeneratedFile
    {
        public GeneratedFile(string relativePath, string content)
        {
            if (string.IsNullOrWhiteSpace(relativePath))
                throw new ArgumentException("RelativePath is required.", nameof(relativePath));

            RelativePath = relativePath;
            Content = content ?? string.Empty;
        }

        public string RelativePath { get; }
        public string Content { get; }

        public string NormalizedPath => RelativePath.Replace('\\', '/');
    }
}

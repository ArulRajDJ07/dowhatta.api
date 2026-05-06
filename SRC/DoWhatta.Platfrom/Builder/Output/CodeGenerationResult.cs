using System.Collections.Generic;
using System.Linq;

namespace DoWhatta.Platform.Builder.Output
{
    public sealed class CodeGenerationResult
    {
        public CodeGenerationResult(
            CodeGenerationTarget target,
            string? productName,
            string entityName,
            IReadOnlyList<GeneratedFile> generatedFiles)
        {
            Target = target;
            ProductName = productName;
            EntityName = entityName;
            GeneratedFiles = generatedFiles;
        }

        public CodeGenerationTarget Target { get; }
        public string? ProductName { get; }
        public string EntityName { get; }
        public IReadOnlyList<GeneratedFile> GeneratedFiles { get; }

        public IReadOnlyList<string> RelativePaths => GeneratedFiles.Select(f => f.RelativePath).ToList();
    }
}

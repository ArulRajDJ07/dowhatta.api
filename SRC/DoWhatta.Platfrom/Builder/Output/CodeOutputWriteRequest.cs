using System;
using System.Collections.Generic;

namespace DoWhatta.Platform.Builder.Output
{
    public sealed class CodeOutputWriteRequest
    {
        public CodeOutputWriteRequest(
            string solutionRoot,
            IReadOnlyList<GeneratedFile> files,
            CodeGenerationTarget target,
            string? productName)
        {
            if (string.IsNullOrWhiteSpace(solutionRoot))
                throw new ArgumentException("SolutionRoot is required.", nameof(solutionRoot));
            SolutionRoot = solutionRoot;
            Files = files ?? throw new ArgumentNullException(nameof(files));
            Target = target;
            ProductName = productName;
        }

        public string SolutionRoot { get; }
        public IReadOnlyList<GeneratedFile> Files { get; }
        public CodeGenerationTarget Target { get; }
        public string? ProductName { get; }
    }
}

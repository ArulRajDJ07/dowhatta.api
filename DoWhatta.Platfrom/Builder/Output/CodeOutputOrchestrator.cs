using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DoWhatta.Platform.Builder.Output
{
    public sealed class CodeOutputOrchestrator
    {
        private readonly IReadOnlyList<ICodeOutputWriter> _writers;

        public CodeOutputOrchestrator(IEnumerable<ICodeOutputWriter> writers)
        {
            _writers = writers?.ToList() ?? throw new ArgumentNullException(nameof(writers));
        }

        public async Task WriteAsync(
            CodeOutputMode mode,
            string solutionRoot,
            CodeGenerationResult generation,
            CancellationToken cancellationToken = default)
        {
            var request = new CodeOutputWriteRequest(solutionRoot, generation.GeneratedFiles, generation.Target, generation.ProductName);

            var toRun = mode switch
            {
                CodeOutputMode.LocalOnly => new[] { "LocalFileSystem" },
                CodeOutputMode.GitOnly => new[] { "AzureDevOpsGit" },
                CodeOutputMode.LocalAndGit => new[] { "LocalFileSystem", "AzureDevOpsGit" },
                _ => throw new InvalidOperationException($"Unsupported output mode: {mode}")
            };

            foreach (var writerName in toRun)
            {
                var writer = _writers.FirstOrDefault(w => string.Equals(w.Name, writerName, StringComparison.OrdinalIgnoreCase));
                if (writer == null)
                    throw new InvalidOperationException($"Output writer '{writerName}' is not registered.");

                await writer.WriteAsync(request, cancellationToken);
            }
        }
    }
}

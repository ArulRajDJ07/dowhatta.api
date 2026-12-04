using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace DoWhatta.Platform.Builder.Output.Writers
{
    public sealed class LocalFileSystemWriter : ICodeOutputWriter
    {
        public string Name => "LocalFileSystem";

        public async Task WriteAsync(CodeOutputWriteRequest request, CancellationToken cancellationToken = default)
        {
            foreach (var file in request.Files)
            {
                var absPath = Path.Combine(request.SolutionRoot, file.RelativePath);
                var dir = Path.GetDirectoryName(absPath);
                if (!string.IsNullOrWhiteSpace(dir))
                    Directory.CreateDirectory(dir);

                await File.WriteAllTextAsync(absPath, file.Content, cancellationToken);
            }
        }
    }
}

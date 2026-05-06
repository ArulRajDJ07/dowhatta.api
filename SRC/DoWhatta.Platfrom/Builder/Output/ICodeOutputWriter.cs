using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace DoWhatta.Platform.Builder.Output
{
    public interface ICodeOutputWriter
    {
        string Name { get; }
        Task WriteAsync(CodeOutputWriteRequest request, CancellationToken cancellationToken = default);
    }
}

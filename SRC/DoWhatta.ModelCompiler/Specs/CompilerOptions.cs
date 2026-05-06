
using DoWhatta.Platform.DTO.Features.MetaModel.Models;

namespace DoWhatta.ModelCompiler.Specs
{
    public class CompilerOptions
    {
        public CompileMode Mode { get; set; } = CompileMode.Schema;
        public string Provider { get; set; } = "All";
        public int? EntityMetaModelId { get; set; }
        public string SolutionRoot { get; set; } = Directory.GetCurrentDirectory();
    }
}

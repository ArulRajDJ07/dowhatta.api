
using DoWhatta.ModelCompiler.Runtime;
using DoWhatta.ModelCompiler.Specs;
using DoWhatta.Platform.DTO.Features.MetaModel.Models;

namespace DoWhatta.ModelCompiler.Pipeline
{
    public class ModelCompilerPipeline
    {
        public async Task ExecuteAsync(string[] args)
        {
            var options = CompilerArgs.Parse(args);

            ProcessRestartUtil.StopApi("DoWhatta.API");

            DoWhattaCommand.Run("dotnet", "build", options.SolutionRoot);

            var providers = options.Provider == "All"
                ? new[] { "SqlServer", "Sqlite" }
                : new[] { options.Provider };

            foreach (var provider in providers)
            {
                foreach (var ctx in DbContexts.All)
                {
                    var migrationName =
                        options.Mode == CompileMode.Schema
                            ? $"Schema_{DateTime.UtcNow:yyyyMMddHHmm}_{ctx.Name}_{provider}"
                            : $"Entity_{options.EntityMetaModelId}_{ctx.Name}_{provider}";

                    DoWhattaCommand.Run("dotnet",
                        $"ef migrations add {migrationName} --context {ctx.ContextType} --project DoWhatta.Migrations --startup-project DoWhatta.API",
                        options.SolutionRoot);

                    DoWhattaCommand.Run("dotnet",
                        $"ef migrations script --context {ctx.ContextType} --project DoWhatta.Migrations --startup-project DoWhatta.API -o Migrations/{provider}/{ctx.Name}/{migrationName}.sql",
                        options.SolutionRoot);
                }
            }

            ProcessRestartUtil.StartApi(
                "DoWhatta.API.dll",
                Path.Combine(options.SolutionRoot, "DoWhatta.API", "bin", "Debug", "net8.0")
            );
        }
    }
}

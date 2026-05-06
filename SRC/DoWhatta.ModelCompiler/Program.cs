
using DoWhatta.ModelCompiler.Pipeline;

Console.WriteLine("DoWhatta.ModelCompiler started");
await new ModelCompilerPipeline().ExecuteAsync(args);
Console.WriteLine("DoWhatta.ModelCompiler finished");

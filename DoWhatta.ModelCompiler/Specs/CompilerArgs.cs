
using DoWhatta.Platform.DTO.Features.MetaModel.Models;

namespace DoWhatta.ModelCompiler.Specs
{
    public static class CompilerArgs
    {
        public static CompilerOptions Parse(string[] args)
        {
            var options = new CompilerOptions();

            for (int i = 0; i < args.Length; i++)
            {
                switch (args[i])
                {
                    case "--mode":
                        options.Mode = Enum.Parse<CompileMode>(args[++i], true);
                        break;
                    case "--provider":
                        options.Provider = args[++i];
                        break;
                    case "--entity":
                        options.EntityMetaModelId = int.Parse(args[++i]);
                        break;
                }
            }

            if (options.Mode == CompileMode.Entity &&
                options.EntityMetaModelId is null)
            {
                throw new Exception("EntityMetaModelId is required when mode is Entity");
            }

            return options;
        }
    }
}

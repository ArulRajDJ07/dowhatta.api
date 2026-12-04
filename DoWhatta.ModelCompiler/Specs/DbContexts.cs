
using System.Collections.Generic;

namespace DoWhatta.ModelCompiler.Specs
{
    public record DbContextSpec(string Name, string ContextType);

    public static class DbContexts
    {
        public static DbContextSpec Platform =
            new("Platform", "DoWhattaDBContext");

        public static DbContextSpec Product =
            new("Product", "DoWhattaProductDBContext");

        public static IEnumerable<DbContextSpec> All =>
            new[] { Platform, Product };
    }
}

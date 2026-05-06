using System;
using System.IO;
using System.Linq;

namespace DoWhatta.Platform.Builder.Output
{
    internal sealed class CodeGenerationPlan
    {
        private CodeGenerationPlan() { }

        public required string EntityName { get; init; }
        public required string EntityVar { get; init; }
        public required CodeGenerationTarget Target { get; init; }
        public string? ProductName { get; init; }

        public required string ApiProjectFolder { get; init; }
        public required string ApiRootNamespace { get; init; }
        public required string ControllerNamespace { get; init; }

        public required string ApiFeatureBasePath { get; init; }
        public required string ApiFeatureNamespace { get; init; }

        public required string RepositoryInterfaceNamespace { get; init; }
        public required string RepositoryImplementationNamespace { get; init; }
        public required string ConfigurationNamespace { get; init; }
        public required string DbContextType { get; init; }

        public required string ControllerPath { get; init; }
        public required string ConfigurationPath { get; init; }
        public required string EntityPath { get; init; }

        public required DtoPlan Dto { get; init; }
        public required FeaturePlan Command { get; init; }
        public required FeaturePlan Query { get; init; }
        public required FeaturePlan Handler { get; init; }
        public required FeaturePlan Mapper { get; init; }
        public required RepositoryPlan Repository { get; init; }

        public static CodeGenerationPlan Build(string entity, string entityVar, CodeGenerationTarget target, string? productName)
        {
            var apiProjectFolder = target == CodeGenerationTarget.Platform
                ? "DoWhatta.API.Platform"
                : "DoWhatta.API.Product";

            var apiRootNs = target == CodeGenerationTarget.Platform
                ? "DoWhatta.API.Platform"
                : $"DoWhatta.API.Product.Apps.{SanitizeProductName(productName!)}";

            var controllerNs = target == CodeGenerationTarget.Platform
                ? "DoWhatta.API.Platform.Controllers"
                : "DoWhatta.API.Product.Controllers";

            var featureBasePath = target == CodeGenerationTarget.Platform
                ? Path.Combine(apiProjectFolder, "Features", $"{entity}s")
                : Path.Combine(apiProjectFolder, "Apps", SanitizeProductName(productName!), "Features", $"{entity}s");

            var featureBaseNs = target == CodeGenerationTarget.Platform
                ? $"{apiRootNs}.Features.{entity}s"
                : $"{apiRootNs}.Features.{entity}s";

            var repositoryInterfaceNs = target == CodeGenerationTarget.Platform
                ? $"{apiRootNs}.Data.Repositories.Interface"
                : $"DoWhatta.API.Product.Data.{SanitizeProductName(productName!)}.Repositories.Interface";

            var repositoryImplNs = target == CodeGenerationTarget.Platform
                ? $"{apiRootNs}.Data.Repositories"
                : $"DoWhatta.API.Product.Data.{SanitizeProductName(productName!)}.Repositories.Implementation";

            var configurationNs = target == CodeGenerationTarget.Platform
                ? $"{apiRootNs}.Data.Configuration"
                : $"DoWhatta.API.Product.Data.{SanitizeProductName(productName!)}.Configuration";

            var repositoryInterfacePath = target == CodeGenerationTarget.Platform
                ? Path.Combine(apiProjectFolder, "Data", "Repositories", "Interface", $"I{entity}Repository.cs")
                : Path.Combine(apiProjectFolder, "Data", SanitizeProductName(productName!), "Repositories", "Interface", $"I{entity}Repository.cs");

            var repositoryImplPath = target == CodeGenerationTarget.Platform
                ? Path.Combine(apiProjectFolder, "Data", "Repositories", $"{entity}Repository.cs")
                : Path.Combine(apiProjectFolder, "Data", SanitizeProductName(productName!), "Repositories", "Implementation", $"{entity}Repository.cs");

            var configurationPath = target == CodeGenerationTarget.Platform
                ? Path.Combine(apiProjectFolder, "Data", "Configuration", $"{entity}Configuration.cs")
                : Path.Combine(apiProjectFolder, "Data", SanitizeProductName(productName!), "Configuration", $"{entity}Configuration.cs");

            var controllerPath = Path.Combine(apiProjectFolder, "Controllers", $"{entity}Controller.cs");

            return new CodeGenerationPlan
            {
                EntityName = entity,
                EntityVar = entityVar,
                Target = target,
                ProductName = productName,

                ApiProjectFolder = apiProjectFolder,
                ApiRootNamespace = apiRootNs,
                ControllerNamespace = controllerNs,

                ApiFeatureBasePath = featureBasePath,
                ApiFeatureNamespace = featureBaseNs,

                RepositoryInterfaceNamespace = repositoryInterfaceNs,
                RepositoryImplementationNamespace = repositoryImplNs,
                ConfigurationNamespace = configurationNs,

                // NOTE: You may already have distinct context types per API.
                // These are set to keep code compiling with common patterns.
                DbContextType = target == CodeGenerationTarget.Platform
                    ? "DoWhattaDBContext"
                    : "DoWhattaDBContext",

                ControllerPath = controllerPath,
                ConfigurationPath = configurationPath,

                // Shared libs
                EntityPath = Path.Combine("DoWhatta.Platform.Entities", $"{entity}.cs"),
                Dto = new DtoPlan(entity),

                Command = new FeaturePlan(featureBasePath, "Command", entity),
                Query = new FeaturePlan(featureBasePath, "Query", entity),
                Handler = new FeaturePlan(featureBasePath, "Handler", entity),
                Mapper = new FeaturePlan(featureBasePath, "Mapper", entity),
                Repository = new RepositoryPlan(repositoryInterfacePath, repositoryImplPath)
            };
        }

        private static string SanitizeProductName(string productName)
        {
            // Folder names should be deterministic and safe.
            // Keep it simple: remove spaces & non-alphanumerics, PascalCase.
            var cleaned = new string(productName.Where(char.IsLetterOrDigit).ToArray());
            return string.IsNullOrWhiteSpace(cleaned) ? productName : cleaned;
        }

        internal sealed record FeaturePlan(string FeatureRoot, string Kind, string Entity)
        {
            public string Add => Path.Combine(FeatureRoot, Kind, $"Add{Entity}Command.cs");
            public string Delete => Path.Combine(FeatureRoot, Kind, $"Delete{Entity}Command.cs");
            public string BulkAdd => Path.Combine(FeatureRoot, Kind, $"BulkAdd{Entity}Command.cs");
            public string FindAll => Path.Combine(FeatureRoot, Kind, $"FindAll{Entity}{(Kind == "Query" ? "Query" : "Handler")}.cs");
            public string Mapper => Path.Combine(FeatureRoot, Kind, $"{Entity}Mapper.cs");
        }

        internal sealed record RepositoryPlan(string Interface, string Implementation);

        internal sealed class DtoPlan
        {
            private readonly string _entity;
            public DtoPlan(string entity) => _entity = entity;

            public string Add => Path.Combine("DoWhatta.Platform.DTO", "Features", $"{_entity}s", $"Add{_entity}Request.cs");
            public string BulkAdd => Path.Combine("DoWhatta.Platform.DTO", "Features", $"{_entity}s", $"BulkAdd{_entity}Request.cs");
            public string Response => Path.Combine("DoWhatta.Platform.DTO", "Features", $"{_entity}s", $"{_entity}Response.cs");
        }
    }
}

public class CodeGenerationService(
    IEntityMetaModelRepository entityMetaModelRepository) : ICodeGenerationService
{
    public async Task GenerateCodeAsync(long entityMetaModelId, string outputPath)
    {
        var metaModel = await entityMetaModelRepository.FindByIdAsync(entityMetaModelId);
        if (metaModel is null)
            throw new Exception($"EntityMetaModel with ID {entityMetaModelId} not found");

        var entityName = metaModel.Name;
        var pascal = entityName;
        var ns = metaModel.Namespace;

        var properties = metaModel.Properties.Select(p =>
        {
            var required = p.IsRequired ? "required " : "";
            var nullable = !p.IsRequired && !IsValueType(p.PropertyType) ? "?" : "";
            var maxLength = p.MaxLength.HasValue ? $"[MaxLength({p.MaxLength.Value})]\n        " : "";
            return $"{maxLength}public {p.PropertyType}{nullable} {p.PropertyName} {{ get; set; }}";
        });

        // Entity Class
        var entityCode = $$"""
        using System.ComponentModel.DataAnnotations;

        namespace {{ns}}.Entities;

        public class {{entityName}}
        {
            public long Id { get; set; }

        {{string.Join("\n\n        ", properties)}}
        }
        """;

        // Config Class
        var configCode = $$"""
        using Microsoft.EntityFrameworkCore;
        using Microsoft.EntityFrameworkCore.Metadata.Builders;

        namespace {{ns}}.Config;

        public class {{entityName}}Config : IEntityTypeConfiguration<{{entityName}}>
        {
            public void Configure(EntityTypeBuilder<{{entityName}}> builder)
            {
                builder.ToTable("{{entityName}});
                builder.HasKey(x => x.Id);
        {{string.Join("\n", metaModel.Properties.Select(p => $"                builder.Property(x => x.{p.PropertyName});"))}}
            }
        }
        """;

        // Repository Interface
        var repositoryInterfaceCode = $$"""
        using DoWhatta.Platform.Data.Base;

        namespace {{ns}}.Repositories.Interface;

        public interface I{{entityName}}Repository : IBaseRepository<{{entityName}}>
        {
            // Add custom methods here if needed
        }
        """;

        // Repository Implementation
        var repositoryImplCode = $$"""
        using DoWhatta.Platform.Data.Base;
        using {{ns}}.Entities;
        using {{ns}}.Repositories.Interface;

        namespace {{ns}}.Repositories;

        public class {{entityName}}Repository(ApplicationDbContext context)
            : BaseRepository<{{entityName}}>(context), I{{entityName}}Repository
        {
        }
        """;

        // Feature Files
        var commandCode = $"// Command for {entityName}";
        var handlerCode = $"// Handler for {entityName}";
        var queryCode = $"// Query for {entityName}";
        var mapperCode = $"// Mapper for {entityName}";
        var controllerCode = $"// Controller for {entityName}";

        // Save Core Files
        Directory.CreateDirectory(outputPath);
        await File.WriteAllTextAsync(Path.Combine(outputPath, $"{entityName}.cs"), entityCode);
        await File.WriteAllTextAsync(Path.Combine(outputPath, $"{entityName}Config.cs"), configCode);
        await File.WriteAllTextAsync(Path.Combine(outputPath, $"I{entityName}Repository.cs"), repositoryInterfaceCode);
        await File.WriteAllTextAsync(Path.Combine(outputPath, $"{entityName}Repository.cs"), repositoryImplCode);

        // Save Feature Files
        var files = new Dictionary<string, string>
        {
            [$"{outputPath}/Command/Add{pascal}Command.cs"] = commandCode,
            [$"{outputPath}/Handler/Add{pascal}Handler.cs"] = handlerCode,
            [$"{outputPath}/Query/FindAll{pascal}Query.cs"] = queryCode,
            [$"{outputPath}/Mapper/{pascal}Mapper.cs"] = mapperCode,
            [$"{outputPath}/{pascal}Controller.cs"] = controllerCode
        };

        var writtenFiles = new List<string>();
        foreach (var (file, content) in files)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            await File.WriteAllTextAsync(file, content);
            writtenFiles.Add(file);
        }
    }

    private static bool IsValueType(string type)
    {
        return type switch
        {
            "int" or "long" or "bool" or "DateTime" or "decimal" or "float" or "double" => true,
            _ => false
        };
    }
}

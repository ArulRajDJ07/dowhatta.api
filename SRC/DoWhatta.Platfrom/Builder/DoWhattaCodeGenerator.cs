using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DoWhatta.Platform.Builder.Output;
using DoWhatta.Platform.DTO.Features.MetaModel.Models;

namespace DoWhatta.Platform.Builder
{
    public sealed class DoWhattaCodeGenerator
    {
        public Task<CodeGenerationResult> CodeBuilderAsync(
            CodeGenRequest request,
            EntityMetaModelResponse entityResponse,
            CodeGenerationTarget target = CodeGenerationTarget.Platform,
            string? productName = null,
            CancellationToken cancellationToken = default)
        {
            if (request == null)
                throw new ArgumentNullException(nameof(request), "Code generation request cannot be null.");

            if (entityResponse == null)
                throw new ArgumentNullException(nameof(entityResponse), "EntityMetaModelResponse cannot be null.");

            var entity = entityResponse.EntityName ?? request.EntityName;
            if (string.IsNullOrWhiteSpace(entity))
                throw new ArgumentException("Entity name must be provided in the request.", nameof(request.EntityName));

            if (target == CodeGenerationTarget.Product)
            {
                if (string.IsNullOrWhiteSpace(productName))
                    throw new InvalidOperationException("Product target selected, but ProductName could not be resolved.");
            }

            var entityVar = char.ToLowerInvariant(entity[0]) + entity[1..];

            var plan = CodeGenerationPlan.Build(entity, entityVar, target, productName);

            // IMPORTANT:
            // - Builder generates content IN MEMORY
            // - Builder DOES NOT write files
            // - Builder returns deterministic (relativePath, content)
            var files = new List<GeneratedFile>
            {
                new(plan.Command.Add, BuildAddCommand(plan.ApiFeatureNamespace, entity, entityVar)),
                new(plan.Command.Delete, BuildDeleteCommand(plan.ApiFeatureNamespace, entity)),
                new(plan.Command.BulkAdd, BuildBulkAddCommand(plan.ApiFeatureNamespace, entity, entityVar)),

                new(plan.Handler.Add, BuildAddHandler(plan, entity, entityVar)),
                new(plan.Handler.FindAll, BuildFindAllHandler(plan, entity, entityVar)),

                new(plan.Query.FindAll, BuildFindAllQuery(plan.ApiFeatureNamespace, entity)),
                new(plan.Mapper.Mapper, BuildMapper(plan.ApiFeatureNamespace, entity)),

                new(plan.ControllerPath, BuildController(plan, entity)),

                new(plan.Repository.Interface, BuildRepositoryInterface(plan, entity, entityResponse)),
                new(plan.Repository.Implementation, BuildRepositoryImplementation(plan, entity, entityVar)),
                new(plan.ConfigurationPath, BuildConfiguration(plan, entityResponse)),

                new(plan.EntityPath, BuildEntity(entityResponse, request.BasePlatformNamespace)),

                new(plan.Dto.Add, BuildAddDto(entityResponse, request.BasePlatformNamespace)),
                new(plan.Dto.BulkAdd, BuildBulkAddDto(entityResponse, request.BasePlatformNamespace)),
                new(plan.Dto.Response, BuildResponseDto(entityResponse, request.BasePlatformNamespace)),
            };

            var result = new CodeGenerationResult(
                target: target,
                productName: productName,
                entityName: entity,
                generatedFiles: files);

            return Task.FromResult(result);
        }

        #region Templates - CQRS

        private static string BuildAddCommand(string apiFeatureNs, string entity, string entityVar) => $$"""
            using DoWhatta.Platform.Data.Mediator.BaseCommands;
            using DoWhatta.Platform.DTO.Features.{{entity}}s.Models;

            namespace {{apiFeatureNs}}.Command
            {
                public record Add{{entity}}Command(Add{{entity}}Request {{entityVar}}Request)
                    : BaseAddCommand<Add{{entity}}Request, {{entity}}Response>({{entityVar}}Request);
            }
            """;

        private static string BuildDeleteCommand(string apiFeatureNs, string entity) => $$"""
            using DoWhatta.Platform.Data.Mediator.BaseCommands;

            namespace {{apiFeatureNs}}.Command
            {
                public record Delete{{entity}}Command(long Id) : BaseDeleteCommand<long>(Id);
            }
            """;

        private static string BuildBulkAddCommand(string apiFeatureNs, string entity, string entityVar) => $$"""
            using DoWhatta.Platform.Data.Mediator.BaseCommands;
            using DoWhatta.Platform.DTO.Features.{{entity}}s.Models;

            namespace {{apiFeatureNs}}.Command
            {
                public record BulkAdd{{entity}}Command(BulkAdd{{entity}}Request {{entityVar}}Request)
                    : BaseAddCommand<BulkAdd{{entity}}Request, int>({{entityVar}}Request);
            }
            """;

        private static string BuildAddHandler(CodeGenerationPlan plan, string entity, string entityVar) => $$"""
            using AutoMapper;
            using DoWhatta.Platform.Data.Mediator.Handlers;
            using DoWhatta.Platform.DTO.Features.{{entity}}s.Models;
            using DoWhatta.Platform.Entities;
            using {{plan.RepositoryInterfaceNamespace}};
            using {{plan.ApiFeatureNamespace}}.Command;

            namespace {{plan.ApiFeatureNamespace}}.Handler
            {
                public class Add{{entity}}Handler(IMapper mapper, I{{entity}}Repository {{entityVar}}Repository)
                    : BaseAddHandler<Add{{entity}}Command, Add{{entity}}Request, {{entity}}, I{{entity}}Repository, {{entity}}Response>(mapper, {{entityVar}}Repository);
            }
            """;

        private static string BuildFindAllHandler(CodeGenerationPlan plan, string entity, string entityVar) => $$"""
            using AutoMapper;
            using DoWhatta.Platform.Data.Mediator.Handlers;
            using DoWhatta.Platform.DTO.Features.{{entity}}s.Models;
            using DoWhatta.Platform.Entities;
            using {{plan.RepositoryInterfaceNamespace}};
            using {{plan.ApiFeatureNamespace}}.Query;

            namespace {{plan.ApiFeatureNamespace}}.Handler
            {
                public class FindAll{{entity}}Handler(IMapper mapper, I{{entity}}Repository {{entityVar}}Repository)
                    : FindAllHandler<FindAll{{entity}}Query, {{entity}}Response, {{entity}}, I{{entity}}Repository>(mapper, {{entityVar}}Repository);
            }
            """;

        private static string BuildFindAllQuery(string apiFeatureNs, string entity) => $$"""
            using DoWhatta.Platform.Data.Mediator.Queries;
            using DoWhatta.Platform.DTO.Features.{{entity}}s.Models;

            namespace {{apiFeatureNs}}.Query
            {
                public record FindAll{{entity}}Query : BaseFindAllQuery<{{entity}}Response>;
            }
            """;

        private static string BuildMapper(string apiFeatureNs, string entity) => $$"""
            using AutoMapper;
            using DoWhatta.Platform.DTO.Features.{{entity}}s.Models;
            using DoWhatta.Platform.Entities;

            namespace {{apiFeatureNs}}.Mapper
            {
                public class {{entity}}Mapper : Profile
                {
                    public {{entity}}Mapper()
                    {
                        CreateMap<Add{{entity}}Request, {{entity}}>();
                        CreateMap<{{entity}}, {{entity}}Response>();
                    }
                }
            }
            """;

        #endregion

        #region Templates - Controller

        private static string BuildController(CodeGenerationPlan plan, string entity) => $$"""
            using MediatR;
            using Microsoft.AspNetCore.Mvc;
            using DoWhatta.Platform.DTO.Features.{{entity}}s.Models;
            using {{plan.ApiFeatureNamespace}}.Command;
            using {{plan.ApiFeatureNamespace}}.Query;

            namespace {{plan.ControllerNamespace}}
            {
                [Route("api/[controller]")]
                [ApiController]
                public class {{entity}}Controller(IMediator mediator) : ControllerBase
                {
                    [HttpGet("GetAll")]
                    public async Task<List<{{entity}}Response>> GetAll() =>
                        await mediator.Send(new FindAll{{entity}}Query());

                    [HttpPost]
                    public async Task<{{entity}}Response> Create([FromBody] Add{{entity}}Request request) =>
                        await mediator.Send(new Add{{entity}}Command(request));

                    [HttpDelete("{id}")]
                    public async Task<long> Delete(long id) =>
                        await mediator.Send(new Delete{{entity}}Command(id));

                    [HttpPost("{{entity}}/bulk")]
                    public async Task<ActionResult<BulkAdd{{entity}}Request>> Create{{entity}}s([FromBody] BulkAdd{{entity}}Request {{entity}}requests)
                    {
                        var result = await mediator.Send(new BulkAdd{{entity}}Command({{entity}}requests));
                        return Ok(result);
                    }
                }
            }
            """;

        #endregion

        #region Templates - Repository & Configuration

        private static string BuildRepositoryInterface(CodeGenerationPlan plan, string entity, EntityMetaModelResponse entityResponse) => $$"""
            using DoWhatta.Platform.Data.Base;
            using DoWhatta.Platform.Core.DependencyInjection;
            using DoWhatta.Platform.Entities;

            namespace {{plan.RepositoryInterfaceNamespace}}
            {
                public interface I{{entity}}Repository : IBaseRepository<{{entity}}>, IscopedService
                {
                }
            }
            """;

        private static string BuildRepositoryImplementation(CodeGenerationPlan plan, string entity, string entityVar) => $$"""
            using DoWhatta.Platform.Data.Base;
            using DoWhatta.Platform.Entities;
            using {{plan.RepositoryInterfaceNamespace}};

            namespace {{plan.RepositoryImplementationNamespace}}
            {
                public class {{entity}}Repository({{plan.DbContextType}} context)
                    : BaseRepository<{{entity}}>(context), I{{entity}}Repository
                {
                }
            }
            """;

        private static string BuildConfiguration(CodeGenerationPlan plan, EntityMetaModelResponse entityResponse) => $$"""
            using DoWhatta.Platform.Entities;
            using Microsoft.EntityFrameworkCore;
            using Microsoft.EntityFrameworkCore.Metadata.Builders;

            namespace {{plan.ConfigurationNamespace}}
            {
                public class {{entityResponse.EntityName}}Configuration : IEntityTypeConfiguration<{{entityResponse.EntityName}}>
                {
                    public void Configure(EntityTypeBuilder<{{entityResponse.EntityName}}> builder)
                    {
                        builder.ToTable("{{entityResponse.EntityName}}");
                        builder.HasKey(x => x.Id);

                        // Property mapping is generated from EntityPropertyMetaModel at entity class level.
                        // Keep configuration minimal & deterministic.
                    }
                }
            }
            """;

        #endregion

        #region Templates - Entity + DTO

        private static string BuildEntity(EntityMetaModelResponse entityResponse, string basePlatformNs) => $$"""
            using System;

            namespace {{basePlatformNs}}.Entities
            {
                public class {{entityResponse.EntityName}}
                {
                    public long Id { get; set; }

            {{string.Join("\n", entityResponse.Properties.Select(p => $"        public {p.PropertyType} {p.PropertyName} {{ get; set; }}"))}}
                }
            }
            """;

        private static string BuildAddDto(EntityMetaModelResponse entityResponse, string basePlatformNs) => $$"""
            namespace {{basePlatformNs}}.DTO.Features.{{entityResponse.EntityName}}s.Models
            {
                public class Add{{entityResponse.EntityName}}Request
                {
            {{string.Join("\n", entityResponse.Properties.Select(p => $"        public {p.PropertyType} {p.PropertyName} {{ get; set; }}"))}}
                }
            }
            """;

        private static string BuildBulkAddDto(EntityMetaModelResponse entityResponse, string basePlatformNs) => $$"""
            using System.Collections.Generic;

            namespace {{basePlatformNs}}.DTO.Features.{{entityResponse.EntityName}}s.Models
            {
                public class BulkAdd{{entityResponse.EntityName}}Request
                {
                    public List<Add{{entityResponse.EntityName}}Request> Items { get; set; } = new();
                }
            }
            """;

        private static string BuildResponseDto(EntityMetaModelResponse entityResponse, string basePlatformNs) => $$"""
            namespace {{basePlatformNs}}.DTO.Features.{{entityResponse.EntityName}}s.Models
            {
                public class {{entityResponse.EntityName}}Response
                {
                    public long Id { get; set; }

            {{string.Join("\n", entityResponse.Properties.Select(p => $"        public {p.PropertyType} {p.PropertyName} {{ get; set; }}"))}}
                }
            }
            """;

        #endregion
    }
}

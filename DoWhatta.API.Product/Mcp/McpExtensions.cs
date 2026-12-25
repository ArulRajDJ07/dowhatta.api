using System.Text.Json;
using System.Text.Json.Nodes;
using ModelContextProtocol;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using Microsoft.Extensions.Options;

namespace DoWhatta.API.Product.Mcp
{
    /// <summary>
    /// Wires the MCP endpoint (Streamable HTTP, stateless) into the Product API. Everything is off unless Mcp:Enabled is true.
    /// The endpoint requires a signed-in caller; the tools come from the active snapshot (see <see cref="McpToolCatalog"/>).
    /// </summary>
    public static class McpExtensions
    {
        public static IServiceCollection AddProductMcp(this IServiceCollection services, IConfiguration configuration)
        {
            services.Configure<McpOptions>(configuration.GetSection(McpOptions.SectionName));
            var mcpOn = configuration.GetSection(McpOptions.SectionName).GetValue<bool>(nameof(McpOptions.Enabled));
            var chatOn = configuration.GetSection(Chat.ChatOptions.SectionName).GetValue<bool>(nameof(Chat.ChatOptions.Enabled));
            if (!mcpOn && !chatOn) return services;

            // The tool services are shared by the MCP endpoint and the chat assistant.
            services.AddHttpContextAccessor();
            services.AddDataProtection();
            services.AddHttpClient(McpToolService.HttpClientName, c => c.Timeout = TimeSpan.FromSeconds(60));
            services.AddSingleton<IUsedConfirmations, InMemoryUsedConfirmations>();
            services.AddSingleton<ConfirmationGate>();
            services.AddScoped<McpToolService>();
            if (chatOn) Chat.ChatExtensions.AddProductChat(services, configuration);
            if (!mcpOn) return services;

            services.AddMcpServer(o => o.ServerInfo = new Implementation { Name = "dowhatta-product", Version = "1.0.0" })
                .WithHttpTransport()
                .WithListToolsHandler(async (ctx, ct) =>
                {
                    var service = ctx.Services!.GetRequiredService<McpToolService>();
                    try
                    {
                        var tools = await service.ListAsync(ctx.User!, ct);
                        return new ListToolsResult { Tools = tools.Select(ToTool).ToList() };
                    }
                    catch (McpUnavailableException ex) { throw new McpProtocolException(ex.Message, McpErrorCode.InvalidRequest); }
                })
                .WithCallToolHandler(async (ctx, ct) =>
                {
                    var service = ctx.Services!.GetRequiredService<McpToolService>();
                    var args = new JsonObject();
                    foreach (var kv in ctx.Params?.Arguments ?? new Dictionary<string, JsonElement>())
                        args[kv.Key] = JsonNode.Parse(kv.Value.GetRawText());
                    try
                    {
                        var result = await service.CallAsync(ctx.User!, ctx.Params!.Name, args, ct);
                        return new CallToolResult { IsError = result.IsError, Content = [new TextContentBlock { Text = result.Text }] };
                    }
                    catch (McpUnavailableException ex) { throw new McpProtocolException(ex.Message, McpErrorCode.InvalidRequest); }
                });
            return services;
        }

        /// <summary>Maps the endpoint when Mcp:Enabled is true. It always needs a signed-in caller.</summary>
        public static WebApplication MapProductMcp(this WebApplication app)
        {
            var options = app.Services.GetRequiredService<IOptions<McpOptions>>().Value;
            if (!options.Enabled) return app;
            app.MapMcp(options.Path).RequireAuthorization();
            app.Logger.LogInformation("MCP endpoint is on at {Path}. It needs Runtime:DeploymentProductId; without it every call is refused.", options.Path);
            return app;
        }

        private static Tool ToTool(McpToolSpec spec) => new()
        {
            Name = spec.Name,
            Description = spec.Description,
            InputSchema = JsonSerializer.SerializeToElement(spec.InputSchema),
            Annotations = new ToolAnnotations
            {
                ReadOnlyHint = !spec.IsWrite,
                DestructiveHint = spec.IsWrite ? spec.IsDelete : null,
                IdempotentHint = spec.IsWrite ? spec.Method is "PUT" or "DELETE" : null,
                OpenWorldHint = false
            }
        };
    }
}

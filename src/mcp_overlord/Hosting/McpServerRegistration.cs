using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using mcp_overlord.Logging;
using mcp_overlord.Tools;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace mcp_overlord.Hosting
{
    /// <summary>
    /// Registers the server identity, tools, and tool-call log shared by the HTTP listener and the stdio session.
    /// </summary>
    internal static class McpServerRegistration
    {
        /// <summary>
        /// Adds the MCP server, the HTTP transport, and the tools.
        /// </summary>
        public static void AddHttpServer(
            IServiceCollection services,
            LogBuffer log,
            StatsCounter stats,
            Func<HttpExchange?> exchange)
        {
            AddServer(services, log, stats, exchange)
                .WithHttpTransport(options =>
                {
#pragma warning disable MCP9004
                    options.EnableLegacySse = true;
#pragma warning restore MCP9004
                    options.Stateless = false;
                });
        }

        /// <summary>
        /// Adds the MCP server, the stdio transport, and the tools. Nothing is written to standard output except protocol messages.
        /// </summary>
        public static void AddStdioServer(IServiceCollection services, LogBuffer log, StatsCounter stats)
        {
            AddServer(services, log, stats, static () => null)
                .WithStdioServerTransport();
        }

        private static IMcpServerBuilder AddServer(
            IServiceCollection services,
            LogBuffer log,
            StatsCounter stats,
            Func<HttpExchange?>? exchange)
        {
            return services
                .AddMcpServer(options =>
                {
                    options.ServerInstructions = ServerInstructions.Text;
                    options.ServerInfo = new Implementation
                    {
                        Name = "mcp_overlord",
                        Version = "1.0.1"
                    };
                })
                .WithToolsFromAssembly(typeof(ApplicationTools).Assembly, ToolSerializerOptions())
                .WithRequestFilters(filters =>
                {
                    filters.AddCallToolFilter(next => async (request, cancellationToken) =>
                    {
                        return await ToolCallLog.Invoke(
                            log,
                            stats,
                            request.Params,
                            () => next(request, cancellationToken),
                            exchange: exchange);
                    });
                });
        }

        private static JsonSerializerOptions ToolSerializerOptions()
        {
            return new JsonSerializerOptions(JsonSerializerDefaults.Web)
            {
                TypeInfoResolver = new DefaultJsonTypeInfoResolver()
            };
        }
    }
}

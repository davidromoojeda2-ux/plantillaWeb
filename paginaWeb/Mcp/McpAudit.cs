using System.Diagnostics;
using System.Security.Claims;
using System.Text.Json;
using System.Text.Json.Nodes;
using Application.ApiKeys;
using Application.Common;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace paginaWeb.Mcp;

/// <summary>Registra cada llamada a una herramienta, también las rechazadas. Nunca guarda el contenido enviado.</summary>
public static class McpAudit
{
    private const string SucceededItem = "paginaWeb.Mcp.Succeeded";

    // Únicos argumentos que se guardan: identifican el objetivo y no llevan contenido.
    private static readonly string[] TargetArguments = ["id", "idOrSlug", "slug", "url"];

    /// <summary>
    /// Filtro de mensajes: envuelve también la autorización por ámbito, que el SDK aplica antes que los
    /// filtros de herramientas. Así quedan registradas las llamadas rechazadas por falta de permiso.
    /// </summary>
    public static McpMessageHandler Record(McpMessageHandler next) => async (context, ct) =>
    {
        if (context.JsonRpcMessage is not JsonRpcRequest { Method: RequestMethods.ToolsCall } request)
        {
            await next(context, ct);
            return;
        }

        var started = Stopwatch.GetTimestamp();
        try
        {
            await next(context, ct);
        }
        finally
        {
            await RecordAsync(context, request, Stopwatch.GetElapsedTime(started));
        }
    };

    /// <summary>Anota para <see cref="Record"/> si la herramienta terminó bien y explica los argumentos no válidos.</summary>
    public static McpRequestHandler<CallToolRequestParams, CallToolResult> Observe(
        McpRequestHandler<CallToolRequestParams, CallToolResult> next) => async (context, ct) =>
    {
        try
        {
            var result = await next(context, ct);
            context.Items[SucceededItem] = result.IsError != true;
            return result;
        }
        catch (JsonException ex)
        {
            // Argumentos que no encajan con el esquema: el agente necesita saber qué corregir.
            return new CallToolResult
            {
                IsError = true,
                Content = [new TextContentBlock { Text = $"Los argumentos no son válidos: {ex.Message}" }]
            };
        }
    };

    private static async Task RecordAsync(MessageContext context, JsonRpcRequest request, TimeSpan duration)
    {
        var services = context.Services!;
        try
        {
            var parameters = request.Params as JsonObject;
            var command = new RecordApiKeyCallCommand(
                context.User?.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty,
                context.User?.Identity?.Name ?? string.Empty,
                TextOf(parameters?["name"]) ?? string.Empty,
                TargetOf(parameters?["arguments"] as JsonObject),
                context.Items.TryGetValue(SucceededItem, out var succeeded) && succeeded is true,
                duration);

            // Ámbito propio y sin el token de la petición: si el cliente se desconecta, se registra igual.
            await using var scope = services.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<ICommandHandler<RecordApiKeyCallCommand, Unit>>()
                .HandleAsync(command, CancellationToken.None);
        }
        catch (Exception ex)
        {
            services.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(McpAudit))
                .LogError(ex, "No se pudo registrar una llamada a una herramienta MCP.");
        }
    }

    private static string? TargetOf(JsonObject? arguments) =>
        TargetArguments.Select(name => TextOf(arguments?[name])).FirstOrDefault(value => value is not null);

    private static string? TextOf(JsonNode? node) =>
        node is JsonValue value && value.TryGetValue<string>(out var text) ? text : null;
}

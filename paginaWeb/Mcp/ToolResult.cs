using Application.Common;
using ModelContextProtocol;

namespace paginaWeb.Mcp;

internal static class ToolResult
{
    /// <summary>Valor del caso de uso, o su mensaje de error para que el agente lo lea y corrija.</summary>
    public static T Unwrap<T>(this Result<T> result) =>
        result.IsSuccess ? result.Value : throw new McpException(result.Error!.Message);
}

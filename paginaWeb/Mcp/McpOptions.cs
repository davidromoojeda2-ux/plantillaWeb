namespace paginaWeb.Mcp;

/// <summary>Configuración del servidor MCP (<c>Mcp:*</c>).</summary>
public sealed class McpOptions
{
    public const string SectionName = "Mcp";

    /// <summary>Con <c>false</c>, <c>/mcp</c> no existe.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Peticiones por clave y minuto.</summary>
    public int RequestsPerMinute { get; set; } = 60;
}

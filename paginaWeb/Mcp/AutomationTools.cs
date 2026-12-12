using System.ComponentModel;
using Application.Agents;
using Application.Automation;
using Application.Common;
using Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using ModelContextProtocol.Server;

namespace paginaWeb.Mcp;

[McpServerToolType]
public sealed class AutomationTools
{
    [McpServerTool(Name = "automation_status", Title = "Estado de la automatización", ReadOnly = true, OpenWorld = false)]
    [Authorize(Policy = ApiScopes.SettingsRead)]
    [Description("Indica si la automatización está activa, en pausa o en marcha y cómo acabó la última corrida.")]
    public static async Task<AgentAutomationStatus> Status(
        IQueryHandler<GetAgentAutomationStatusQuery, AgentAutomationStatus> handler,
        CancellationToken ct = default) =>
        (await handler.HandleAsync(new GetAgentAutomationStatusQuery(), ct)).Unwrap();

    [McpServerTool(Name = "automation_run", Title = "Ejecutar la automatización", Destructive = false, OpenWorld = true)]
    [Authorize(Policy = ApiScopes.AutomationRun)]
    [Description("Pide una corrida manual de la automatización. Consume créditos de IA y de búsqueda. Los artículos que genere quedan «En revisión».")]
    public static async Task<string> Run(
        ICommandHandler<StartAutomationRunCommand, bool> handler,
        CancellationToken ct = default)
    {
        (await handler.HandleAsync(new StartAutomationRunCommand(), ct)).Unwrap();
        return "Corrida pedida. Empieza en unos segundos.";
    }
}

using Application.Security;
using Hangfire.Dashboard;

namespace paginaWeb.Security;

/// <summary>El panel de Hangfire permite relanzar y borrar trabajos: solo para quien configura la automatización.</summary>
public sealed class AdminDashboardAuthorizationFilter : IDashboardAuthorizationFilter
{
    public bool Authorize(DashboardContext context) =>
        context.GetHttpContext().User.Can(Permission.AutomationConfigure);
}

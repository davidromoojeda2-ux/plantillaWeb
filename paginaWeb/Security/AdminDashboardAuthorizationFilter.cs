using Hangfire.Dashboard;

namespace paginaWeb.Security;

/// <summary>El panel de Hangfire solo se abre con la sesión del admin (cookie con el rol <c>Admin</c>).</summary>
public sealed class AdminDashboardAuthorizationFilter : IDashboardAuthorizationFilter
{
    public bool Authorize(DashboardContext context)
    {
        var user = context.GetHttpContext().User;
        return user.Identity?.IsAuthenticated == true && user.IsInRole("Admin");
    }
}

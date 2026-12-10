using System.Reflection;
using Application.Common;
using Application.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;

namespace Architecture.Tests;

/// <summary>Ninguna operación nueva se queda sin decidir quién puede hacerla (fase 7).</summary>
public sealed class PermisosTests
{
    [Fact]
    public void Todo_comando_declara_su_permiso_o_por_que_no_lo_necesita()
    {
        var sinDecidir = Capas.Aplicacion.GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false }
                && t.GetInterfaces().Any(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(ICommand<>)))
            .Where(t => (t.GetCustomAttribute<RequiresPermissionAttribute>() is null)
                == (t.GetCustomAttribute<NoPermissionRequiredAttribute>() is null))
            .Select(t => t.FullName)
            .ToList();

        Assert.True(sinDecidir.Count == 0,
            "Comandos sin [RequiresPermission] ni [NoPermissionRequired], o con los dos: " + string.Join(", ", sinDecidir));
    }

    [Fact]
    public void Toda_accion_del_admin_exige_sesion()
    {
        var abiertas = Capas.Web.GetTypes()
            .Where(t => typeof(ControllerBase).IsAssignableFrom(t) && t.Namespace == "paginaWeb.Areas.Admin.Controllers")
            .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Where(m => m.GetCustomAttributes<HttpMethodAttribute>().Any() || m.GetCustomAttributes<RouteAttribute>().Any())
                .Where(m => !t.GetCustomAttributes<AuthorizeAttribute>().Any() && !m.GetCustomAttributes<AuthorizeAttribute>().Any())
                .Select(m => $"{t.Name}.{m.Name}"))
            .Distinct()
            .ToList();

        Assert.Equal(["AuthController.Login"], abiertas);
    }
}

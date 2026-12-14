using Microsoft.AspNetCore.Mvc.ActionConstraints;
using Microsoft.AspNetCore.Mvc.ApplicationModels;
using Microsoft.AspNetCore.Mvc.Routing;

namespace paginaWeb.PublicSite;

/// <summary>
/// Las acciones GET del sitio público también responden a HEAD. Verificadores de enlaces, monitores y vistas
/// previas de redes piden HEAD; sin esto ven un 405. Kestrel no envía el cuerpo en una respuesta a HEAD.
/// El área Admin queda fuera: no tiene nada que comprobar desde fuera.
/// </summary>
public sealed class HeadEnRutasPublicas : IActionModelConvention
{
    public void Apply(ActionModel action)
    {
        if (action.Controller.RouteValues.ContainsKey("area"))
        {
            return;
        }

        foreach (var selector in action.Selectors)
        {
            var constraint = selector.ActionConstraints.OfType<HttpMethodActionConstraint>().FirstOrDefault();
            if (constraint is null
                || !constraint.HttpMethods.Contains(HttpMethods.Get, StringComparer.OrdinalIgnoreCase)
                || constraint.HttpMethods.Contains(HttpMethods.Head, StringComparer.OrdinalIgnoreCase))
            {
                continue;
            }

            var methods = constraint.HttpMethods.Append(HttpMethods.Head).ToArray();
            selector.ActionConstraints.Remove(constraint);
            selector.ActionConstraints.Add(new HttpMethodActionConstraint(methods));

            // El enrutado por endpoints mira los metadatos, no solo la restricción.
            foreach (var metadata in selector.EndpointMetadata.OfType<HttpMethodMetadata>().ToList())
            {
                selector.EndpointMetadata.Remove(metadata);
            }

            selector.EndpointMetadata.Add(new HttpMethodMetadata(methods));
        }
    }
}

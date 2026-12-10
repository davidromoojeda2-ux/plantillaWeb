using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using paginaWeb.Seo;

namespace paginaWeb.PublicSite;

/// <summary>
/// Datos de la petición que necesitan las vistas públicas (URL base para enlaces absolutos y correo
/// de contacto). Sustituye al <c>@inject IConfiguration</c> de las vistas.
/// </summary>
public sealed record SiteRequestContext(string BaseUrl, string? ContactEmail);

/// <summary>Pone el <see cref="SiteRequestContext"/> en el <c>ViewData</c> de cada vista.</summary>
public sealed class SiteRequestContextFilter(IConfiguration configuration) : IAsyncResultFilter
{
    public Task OnResultExecutionAsync(ResultExecutingContext context, ResultExecutionDelegate next)
    {
        var viewData = context.Result switch
        {
            ViewResult view => view.ViewData,
            PartialViewResult partial => partial.ViewData,
            _ => null
        };

        if (viewData is not null)
        {
            viewData[SiteViewData.Key] = new SiteRequestContext(
                SiteUrl.Resolve(context.HttpContext, configuration),
                configuration["Site:ContactEmail"]);
        }

        return next();
    }
}

public static class SiteViewData
{
    public const string Key = "__SiteRequestContext";

    /// <summary>Contexto del sitio para la vista actual. Falla si la vista no pasó por el filtro.</summary>
    public static SiteRequestContext Site(this ViewDataDictionary viewData) =>
        viewData[Key] as SiteRequestContext
        ?? throw new InvalidOperationException("La vista no tiene SiteRequestContext: ¿falta SiteRequestContextFilter?");
}

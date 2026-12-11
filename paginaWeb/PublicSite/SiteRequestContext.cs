using Application.Common;
using Application.Solar;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using paginaWeb.Seo;

namespace paginaWeb.PublicSite;

/// <summary>
/// Datos de la petición que necesitan las vistas públicas (URL base para enlaces absolutos, publicidad y si la calculadora solar se ofrece). Sustituye al <c>@inject IConfiguration</c> de las vistas.
/// </summary>
public sealed record SiteRequestContext(string BaseUrl, PublicAdvertising Ads, bool HasSolarCalculator);

/// <summary>Pone el <see cref="SiteRequestContext"/> en el <c>ViewData</c> de cada vista.</summary>
public sealed class SiteRequestContextFilter(
    IConfiguration configuration,
    IWebHostEnvironment environment,
    IQueryHandler<GetSolarCalculatorStatusQuery, SolarCalculatorStatus> solarCalculator) : IAsyncResultFilter
{
    public async Task OnResultExecutionAsync(ResultExecutingContext context, ResultExecutionDelegate next)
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
                new PublicAdvertising(await context.HttpContext.GetAdvertisingAsync(), testAds: !environment.IsProduction()),
                (await solarCalculator.HandleAsync(new GetSolarCalculatorStatusQuery(), context.HttpContext.RequestAborted)).Value.IsAvailable);
        }

        await next();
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

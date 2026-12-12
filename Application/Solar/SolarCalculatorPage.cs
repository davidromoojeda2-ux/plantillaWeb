using System.Globalization;
using Application.Common;
using Application.DTOs;
using Application.PublicSite;
using Domain.Solar;
using Microsoft.Extensions.Options;

namespace Application.Solar;

/// <param name="IsPreview">Se ve sin firma, fuera de producción: no debe indexarse y la página lo avisa.</param>
public sealed record SolarCalculatorStatus(bool IsAvailable, bool IsPreview, string? ReviewedBy, DateOnly? ReviewedOn);

/// <summary>Decide si la calculadora existe. Es la única condición: la consultan la página, el cálculo, el menú y el sitemap.</summary>
public sealed class SolarCalculatorAvailability(IOptions<SolarCalculatorOptions> options, ISolarParametersSource parametersSource)
{
    private static readonly SolarCalculatorStatus Unavailable = new(false, false, null, null);

    public async ValueTask<SolarCalculatorStatus> GetCurrentAsync(CancellationToken ct = default)
    {
        if (!options.Value.Enabled)
            return Unavailable;

        var parameters = await parametersSource.GetAsync(ct);
        return parameters.IsReviewed || !options.Value.RequireReview
            ? new SolarCalculatorStatus(true, !parameters.IsReviewed, parameters.ReviewedBy, parameters.ReviewedOn)
            : Unavailable;
    }
}

public sealed record GetSolarCalculatorStatusQuery : IQuery<SolarCalculatorStatus>;

public sealed class GetSolarCalculatorStatusHandler(SolarCalculatorAvailability availability)
    : IQueryHandler<GetSolarCalculatorStatusQuery, SolarCalculatorStatus>
{
    public async Task<Result<SolarCalculatorStatus>> HandleAsync(GetSolarCalculatorStatusQuery query, CancellationToken ct = default) =>
        await availability.GetCurrentAsync(ct);
}

/// <summary>Lo que enseña la página antes de calcular nada, también sin JavaScript.</summary>
/// <param name="PropertiesWithAid">Tipos de inmueble con alguna ayuda vigente hoy: solo a ellos se les pregunta por las ayudas.</param>
public sealed record SolarCalculatorPageData(
    SolarCalculatorStatus Status,
    IReadOnlyList<SolarLocation> Locations,
    EstimateSolarSavingsQuery ExampleAnswers,
    SolarEstimateDto Example,
    SolarRelatedArticles? Related,
    IReadOnlyList<PropertyType> PropertiesWithAid);

public sealed record SolarRelatedArticles(
    string CategoryName, IReadOnlyList<ArticleResponseDto> Articles, IReadOnlyDictionary<string, ImageMetadataResponseDto> Images);

public sealed record GetSolarCalculatorPageQuery : IQuery<SolarCalculatorPageData>;

/// <summary>El ejemplo de la página. También mide el efecto de una propuesta de cifras (ADR-013).</summary>
public static class SolarCalculatorExample
{
    /// <summary>El ejemplo en palabras, para explicar el efecto de una propuesta.</summary>
    public const string Description = "casa en Madrid, factura de 80 € al mes, consumo repartido, tejado inclinado al sur y sin batería";

    /// <summary>Una casa corriente: también son las respuestas con las que arranca la herramienta.</summary>
    public static readonly EstimateSolarSavingsQuery Answers = new()
    {
        Property = PropertyType.House,
        MonthlyBill = 80,
        Pattern = ConsumptionPattern.Spread,
        LocationId = "madrid",
        Pitch = RoofPitch.Normal,
        Orientation = RoofOrientation.South,
        Battery = BatteryChoice.Without
    };
}

public sealed class GetSolarCalculatorPageHandler(
    SolarCalculatorAvailability availability,
    ISolarProductionCatalog catalog,
    IQueryHandler<EstimateSolarSavingsQuery, SolarEstimateDto> estimate,
    IPublicContentReader reader,
    IOptions<SolarCalculatorOptions> options,
    ISolarParametersSource parametersSource,
    TimeProvider clock) : IQueryHandler<GetSolarCalculatorPageQuery, SolarCalculatorPageData>
{
    public const int RelatedArticles = 3;

    private static readonly StringComparer SpanishOrder = StringComparer.Create(CultureInfo.GetCultureInfo("es-ES"), ignoreCase: true);

    public async Task<Result<SolarCalculatorPageData>> HandleAsync(GetSolarCalculatorPageQuery query, CancellationToken ct = default)
    {
        var status = await availability.GetCurrentAsync(ct);
        if (!status.IsAvailable)
            return Error.NotFound("La calculadora no está disponible.");

        var example = await estimate.HandleAsync(SolarCalculatorExample.Answers, ct);
        if (example.IsFailure)
            return example.Error!;

        return new SolarCalculatorPageData(
            status,
            catalog.Locations.OrderBy(l => l.Province, SpanishOrder).ToList(),
            SolarCalculatorExample.Answers,
            example.Value,
            await GetRelatedArticlesAsync(ct),
            await PropertiesWithAidAsync(ct));
    }

    private async Task<IReadOnlyList<PropertyType>> PropertiesWithAidAsync(CancellationToken ct)
    {
        var today = SolarCalendar.Today(clock);
        var aids = (await parametersSource.GetAsync(ct)).Values.Aids;
        return Enum.GetValues<PropertyType>().Where(p => aids.Any(a => a.AppliesTo(p, today))).ToList();
    }

    private async Task<SolarRelatedArticles?> GetRelatedArticlesAsync(CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(options.Value.RelatedCategorySlug)
            || await reader.GetCategoryBySlugAsync(options.Value.RelatedCategorySlug, ct) is not { } category)
            return null;

        var (articles, _) = await reader.GetArticlesByCategoryAsync(category.Id, 1, RelatedArticles, ArticleListOrder.Newest, ct);
        if (articles.Count == 0)
            return null;

        var covers = articles.Select(a => a.CoverImageId).Where(id => !string.IsNullOrEmpty(id)).ToArray();
        return new SolarRelatedArticles(category.Name, articles, await reader.GetImagesAsync(covers!, ct));
    }
}

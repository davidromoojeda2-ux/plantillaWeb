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

    public SolarCalculatorStatus Current
    {
        get
        {
            if (!options.Value.Enabled)
                return Unavailable;

            var parameters = parametersSource.Get();
            return parameters.IsReviewed || !options.Value.RequireReview
                ? new SolarCalculatorStatus(true, !parameters.IsReviewed, parameters.ReviewedBy, parameters.ReviewedOn)
                : Unavailable;
        }
    }
}

public sealed record GetSolarCalculatorStatusQuery : IQuery<SolarCalculatorStatus>;

public sealed class GetSolarCalculatorStatusHandler(SolarCalculatorAvailability availability)
    : IQueryHandler<GetSolarCalculatorStatusQuery, SolarCalculatorStatus>
{
    public Task<Result<SolarCalculatorStatus>> HandleAsync(GetSolarCalculatorStatusQuery query, CancellationToken ct = default) =>
        Task.FromResult<Result<SolarCalculatorStatus>>(availability.Current);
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

    /// <summary>Una casa corriente: también son las respuestas con las que arranca la herramienta.</summary>
    private static readonly EstimateSolarSavingsQuery Example = new()
    {
        Property = PropertyType.House,
        MonthlyBill = 80,
        Pattern = ConsumptionPattern.Spread,
        LocationId = "madrid",
        Pitch = RoofPitch.Normal,
        Orientation = RoofOrientation.South,
        Battery = BatteryChoice.Without
    };

    public async Task<Result<SolarCalculatorPageData>> HandleAsync(GetSolarCalculatorPageQuery query, CancellationToken ct = default)
    {
        var status = availability.Current;
        if (!status.IsAvailable)
            return Error.NotFound("La calculadora no está disponible.");

        var example = await estimate.HandleAsync(Example, ct);
        if (example.IsFailure)
            return example.Error!;

        return new SolarCalculatorPageData(
            status,
            catalog.Locations.OrderBy(l => l.Province, SpanishOrder).ToList(),
            Example,
            example.Value,
            await GetRelatedArticlesAsync(ct),
            PropertiesWithAid());
    }

    private IReadOnlyList<PropertyType> PropertiesWithAid()
    {
        var today = SolarCalendar.Today(clock);
        var aids = parametersSource.Get().Values.Aids;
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

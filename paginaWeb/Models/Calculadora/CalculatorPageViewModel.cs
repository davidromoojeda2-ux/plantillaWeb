using Application.Solar;
using Application.Solar.Presentation;
using Domain.Solar;
using paginaWeb.Models.Category;

namespace paginaWeb.Models.Calculadora;

public sealed record CalculatorPageViewModel(
    SolarCalculatorStatus Status,
    IReadOnlyList<SolarLocation> Locations,
    EstimateSolarSavingsQuery Answers,
    SolarEstimateResponse Example,
    IReadOnlyList<ArticleCardViewModel> RelatedArticles);

/// <summary>Grupo de opciones excluyentes: un <c>fieldset</c> con botones de radio nativos.</summary>
/// <param name="Compact">Botones en línea en lugar de tarjetas.</param>
public sealed record CalculatorOptions(
    string Field, string Legend, string Selected, IReadOnlyList<CalculatorOption> Options, string? Hint = null, bool Compact = false);

/// <param name="Icon">Trazado SVG de 24 × 24, tomado de la maqueta.</param>
public sealed record CalculatorOption(string Value, string Title, string? Description = null, string? Tag = null, string? Icon = null);

/// <summary>Campo numérico opcional de «Afinar el cálculo».</summary>
public sealed record CalculatorNumberField(string Field, string Label, string Unit, string Hint);

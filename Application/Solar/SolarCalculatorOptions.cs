namespace Application.Solar;

/// <summary>Opciones de la calculadora solar pública (sección <c>SolarCalculator</c>).</summary>
public sealed class SolarCalculatorOptions
{
    public const string SectionName = "SolarCalculator";

    /// <summary>Apagada, la página no existe ni se enlaza.</summary>
    public bool Enabled { get; set; }

    /// <summary>Exige que una persona haya firmado las cifras. En producción se fuerza a <c>true</c>.</summary>
    public bool RequireReview { get; set; } = true;

    /// <summary>Categoría de los artículos relacionados; vacía, no se muestran.</summary>
    public string? RelatedCategorySlug { get; set; }

    /// <summary>Estimaciones por minuto y dirección IP. Alto, porque muchos móviles comparten dirección.</summary>
    public int EstimatesPerMinute { get; set; } = 120;

    /// <summary>Informes en PDF por minuto y dirección IP.</summary>
    public int ReportsPerMinute { get; set; } = 20;
}

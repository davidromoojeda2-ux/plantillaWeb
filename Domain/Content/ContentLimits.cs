namespace Domain.Content;

/// <summary>
/// Límites por defecto del contenido editorial estructurado. La capa de aplicación
/// puede reforzarlos mediante la configuración de seguridad.
/// </summary>
public static class ContentLimits
{
    public const int CurrentSchemaVersion = 1;

    public const int MaxBlocks = 100;
    public const int MaxRichTextHtmlLength = 40_000;
    public const int MaxTextLength = 20_000;
    public const int MaxListItems = 50;
    public const int MaxTableRows = 50;
    public const int MaxTableColumns = 10;
    public const int MaxUrlLength = 2_048;

    // Longitudes de los campos de texto de artículos y páginas, en caracteres.
    public const int ArticleTitleMin = 5;
    public const int ArticleTitleMax = 250;
    public const int ArticleSummaryMin = 20;
    public const int ArticleSummaryMax = 500;
    public const int PageTitleMin = 3;
    public const int PageTitleMax = 200;
    public const int PageSubtitleMax = 300;
    public const int SlugMax = 200;

    // Material de experiencia del artículo: cada apartado del caso y la atribución que se puede publicar.
    public const int ExperienceTextMax = 2_000;
    public const int ExperienceAttributionMax = 120;
}

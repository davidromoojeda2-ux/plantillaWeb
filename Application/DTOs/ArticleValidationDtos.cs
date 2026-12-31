namespace Application.DTOs;

/// <summary>Severidades usadas por los hallazgos de validación.</summary>
public static class ArticleIssueSeverity
{
    public const string Error = "error";
    public const string Warning = "warning";
}

/// <summary>Códigos de los hallazgos sobre experiencia y fuentes.</summary>
public static class ArticleIssueCode
{
    /// <summary>Hay un hueco de experiencia y un caso real con el que la IA puede redactarlo.</summary>
    public const string ExperiencePending = "experience-pending";

    /// <summary>Hay un hueco de experiencia y falta el caso real, o no se puede usar.</summary>
    public const string ExperienceMissing = "experience-missing";

    /// <summary>El texto cuenta experiencia y el artículo no tiene ningún caso aportado.</summary>
    public const string ExperienceClaim = "experience-claim";

    public const string UnsourcedFigures = "unsourced-figures";

    /// <summary>El texto lleva un teléfono, un correo, un documento de identidad o un CUPS.</summary>
    public const string PersonalData = "personal-data";

    /// <summary>Un enlace que la IA pudo añadir con un caso privado delante: no se visita hasta que una persona lo vea.</summary>
    public const string UncheckedLink = "link-unchecked";

    /// <summary>Solo lo resuelve una persona: la IA se inventaría el caso o la fuente.</summary>
    public static bool NeedsPerson(string? code) => code is ExperienceMissing or ExperienceClaim or UnsourcedFigures or PersonalData or UncheckedLink;
}

/// <summary>
/// Hallazgo accionable de la validación. Incluye el campo o los bloques a los que
/// apunta para que el editor pueda llevar al usuario al punto observado.
/// </summary>
public sealed record ArticleValidationIssue(
    string Severity,
    string Code,
    string Message,
    string? Field = null,
    IReadOnlyList<int>? BlockIndexes = null,
    string? Url = null);

/// <summary>
/// Resultado de la validación editorial de un artículo antes de guardarlo o publicarlo.
/// </summary>
public sealed record ArticleFormValidationResult(
    IReadOnlyList<string> Errors,
    IReadOnlyList<string> Warnings,
    IReadOnlyList<string> Links,
    IReadOnlyList<ArticleValidationIssue>? Issues = null,
    IReadOnlyList<ArticleValidationIssue>? BlockIssues = null)
{
    public IReadOnlyList<ArticleValidationIssue> EffectiveIssues => Issues ?? [];

    /// <summary>
    /// Observaciones exactas de cada bloque. A diferencia de <see cref="Issues"/>,
    /// que conserva el resumen global, aquí cada entrada apunta a un único bloque
    /// con el detalle que le corresponde.
    /// </summary>
    public IReadOnlyList<ArticleValidationIssue> EffectiveBlockIssues => BlockIssues ?? [];
}

/// <summary>
/// Estado de un enlace comprobado por HTTP.
/// </summary>
public sealed record ArticleLinkCheckResult(
    string Url,
    int? StatusCode,
    string Status,
    string? Detail)
{
    public bool IsBroken => Status is "caido" or "sin-respuesta" or "error-servidor";

    public bool IsWarning => Status == "restringido";
}

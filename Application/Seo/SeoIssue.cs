namespace Application.Seo;

public enum SeoSeverity
{
    Error,
    Warning,
    Info
}

/// <summary>
/// Un aviso de SEO. <see cref="Code"/> es estable y sirve para filtrar; <see cref="Field"/> es el
/// identificador del campo del formulario al que apunta, si lo hay.
/// </summary>
public sealed record SeoIssue(string Code, SeoSeverity Severity, string Message, string? Field = null);

/// <summary>Un tipo de aviso, con el nombre que se enseña en los filtros.</summary>
public sealed record SeoIssueType(string Code, string Label);

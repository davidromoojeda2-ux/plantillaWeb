using Application.DTOs.ContentBlocks;

namespace Application.Interfaces;

/// <summary>
/// El texto terminado y el país. A propósito no lleva el tema de origen, el fragmento de la búsqueda ni el prompt: quien
/// revisa los datos no debe partir de lo que supuso quien redactó.
/// </summary>
public sealed class ArticleDataReviewRequest
{
    public string Title { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public IReadOnlyList<ContentBlockDto> Blocks { get; set; } = [];

    /// <summary>Código de país (gl) para el que se escribe.</summary>
    public string CountryCode { get; set; } = "us";

    /// <summary>Idioma de los motivos.</summary>
    public string Language { get; set; } = "es";

    public string ApiKey { get; set; } = string.Empty;
    public string BaseUrl { get; set; } = "https://api.openai.com/v1";
    public string Model { get; set; } = "gpt-4o-mini";
}

/// <summary>Un dato dudoso: tipo («lugar», «organismo», «norma» o «cifra»), cita del artículo y motivo.</summary>
public sealed record ArticleDataFinding(string Kind, string Quote, string Reason);

public sealed record ArticleDataReviewResult(IReadOnlyList<ArticleDataFinding> Findings, int? TotalTokens = null);

/// <summary>
/// Revisa los datos de un artículo ya escrito, en una llamada separada de la redacción: lugares, organismos y normas de
/// otro país y cifras que se contradicen. Solo señala; no cambia el texto.
/// </summary>
public interface IAiArticleDataReviewer
{
    Task<ArticleDataReviewResult> ReviewAsync(ArticleDataReviewRequest request, CancellationToken ct = default);
}

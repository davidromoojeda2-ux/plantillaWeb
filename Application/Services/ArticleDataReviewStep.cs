using Application.DTOs.Automation;
using Application.Interfaces;
using Domain.Entities;

namespace Application.Services;

/// <summary>Deja las observaciones del revisor en lo que se puede enseñar: con cita real, sin repetir y pocas.</summary>
internal static class ArticleDataReviewStep
{
    private const int MaxFindings = 10;
    private const int MaxLength = 300;

    public static AutomationDataReview Completed(GeneratedArticle article, IReadOnlyList<ArticleDataFinding> findings)
    {
        // Las celdas y los bloques van separados, así una cita no puede juntar el final de uno y el principio de otro.
        var texts = GeneratedArticleText.Of(article).Select(t => Padded(t.Text)).ToList();
        return new AutomationDataReview
        {
            Completed = true,
            Findings =
            [
                .. findings
                    .Where(f => SlugGenerator.Slugify(f.Quote).Length > 0 && texts.Any(t => t.Contains(Padded(GeneratedArticleText.Plain(f.Quote)))))
                    .DistinctBy(f => (f.Kind, SlugGenerator.Slugify(f.Quote)))
                    .Take(MaxFindings)
                    .Select(f => new AutomationDataFinding { Kind = f.Kind, Quote = Cut(f.Quote), Reason = Cut(f.Reason) })
            ]
        };
    }

    /// <summary>Palabras sin tildes ni signos y con guiones a los lados: «Lugo» no aparece dentro de «Lugones».</summary>
    private static string Padded(string text) => $"-{SlugGenerator.Slugify(text)}-";

    private static string Cut(string text) => text.Length <= MaxLength ? text : text[..MaxLength] + "…";
}

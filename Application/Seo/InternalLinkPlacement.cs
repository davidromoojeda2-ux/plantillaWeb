using Application.DTOs.ContentBlocks;
using Application.Services;

namespace Application.Seo;

public enum LinkPlacementRule { NextToAd, Repeated, TooMany, SameSection, TooClose }

/// <summary>Un incumplimiento del reparto de enlaces internos.</summary>
/// <param name="Block">Posición del bloque en el artículo.</param>
/// <param name="IsLinkBlock">Es un bloque de enlace entero; si no, un enlace dentro de un texto.</param>
/// <param name="Target">Slug del artículo al que lleva.</param>
public sealed record LinkPlacementIssue(int Block, LinkPlacementRule Rule, bool IsLinkBlock, string Target)
{
    public string Reason => Rule switch
    {
        LinkPlacementRule.NextToAd => "queda pegado a un anuncio",
        LinkPlacementRule.Repeated => "el artículo ya enlaza a ese destino",
        LinkPlacementRule.TooMany => $"hay más de {InternalLinkPlacement.MaxBlocks} bloques de enlace",
        LinkPlacementRule.SameSection => "ya hay otro en la misma sección",
        _ => $"hay menos de {InternalLinkPlacement.MinDistance} bloques de contenido desde el anterior"
    };
}

/// <summary>
/// Reparto de los enlaces internos de un artículo. Un «bloque de enlace» (un botón, o un párrafo o una lista que son casi
/// solo el enlace) interrumpe la lectura: hay tres como máximo, uno por sección, separados y nunca pegados a un anuncio,
/// donde provocarían clics por error. Un enlace dentro de una frase solo no debe repetir destino.
/// </summary>
public static class InternalLinkPlacement
{
    public const int MaxBlocks = 3;
    public const int MinDistance = 4;

    private const int MaxWordsAround = 5;

    /// <param name="targetOf">Slug del artículo al que lleva un enlace, o <c>null</c>: <see cref="InternalLinkGraph.TargetOf"/>.</param>
    /// <param name="ads">Bloques ante los que se pinta un anuncio, o el propio bloque «Anuncio».</param>
    public static IReadOnlyList<LinkPlacementIssue> Check(
        IReadOnlyList<ContentBlockDto> blocks, Func<string, string?> targetOf, IReadOnlySet<int> ads)
    {
        var issues = new List<LinkPlacementIssue>();
        var targets = blocks.Select(b => ArticleFormValidator.LinksOf(b).Select(targetOf).OfType<string>().ToList()).ToList();
        var isLinkBlock = blocks.Select((b, i) => targets[i].Count > 0 && IsLinkBlock(b, targetOf)).ToList();

        // El enlace del texto manda sobre el bloque, aunque salga después: es el que da contexto.
        var inText = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < blocks.Count; i++)
            if (!isLinkBlock[i])
                foreach (var target in targets[i])
                    if (!inText.Add(target))
                        issues.Add(new(i, LinkPlacementRule.Repeated, false, target));

        var linked = new HashSet<string>(inText, StringComparer.Ordinal);
        var (kept, section, lastSection, distance) = (0, 0, -1, MinDistance);
        for (var i = 0; i < blocks.Count; i++)
        {
            if (blocks[i] is ContentHeadingBlockDto { Level: not 3 }) section++;
            if (!isLinkBlock[i])
            {
                if (blocks[i] is not (ContentHeadingBlockDto or ContentDividerBlockDto or ContentAdBlockDto)) distance++;
                continue;
            }

            LinkPlacementRule? broken =
                IsNextToAd(blocks, ads, i) ? LinkPlacementRule.NextToAd
                : targets[i].All(linked.Contains) ? LinkPlacementRule.Repeated
                : kept == MaxBlocks ? LinkPlacementRule.TooMany
                : section == lastSection ? LinkPlacementRule.SameSection
                : distance < MinDistance ? LinkPlacementRule.TooClose
                : null;
            if (broken is { } rule)
            {
                issues.Add(new(i, rule, true, targets[i][0]));
                continue;
            }

            linked.UnionWith(targets[i]);
            (kept, lastSection, distance) = (kept + 1, section, 0);
        }

        return [.. issues.OrderBy(x => x.Block)];
    }

    /// <summary>
    /// Deja el artículo generado dentro de las reglas: quita los bloques de enlace que sobran y, de un destino repetido en el
    /// texto, conserva solo el primer enlace. Devuelve lo que ha quitado, para la persona que revisa.
    /// </summary>
    /// <param name="adsOf">Posición de los anuncios: cambia al quitar bloques.</param>
    public static IReadOnlyList<string> Apply(
        List<ContentBlockDto> blocks, Func<string, string?> targetOf, Func<IReadOnlyList<ContentBlockDto>, IReadOnlySet<int>> adsOf)
    {
        var notes = new List<string>();

        // De uno en uno: al quitar un bloque se mueven los anuncios y puede dejar de sobrar el siguiente.
        while (Check(blocks, targetOf, adsOf(blocks)).FirstOrDefault(x => x.IsLinkBlock) is { } issue)
        {
            notes.Add($"Se quitó el bloque que enlazaba a /articulos/{issue.Target}: {issue.Reason}.");
            RemoveWithItsHeading(blocks, issue.Block);
        }

        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var block in blocks.Where(b => !IsLinkBlock(b, targetOf)))
            ArticleFormValidator.Unlink(block, link =>
            {
                if (targetOf(link) is not { } target || seen.Add(target)) return false;
                notes.Add($"Se quitó un enlace repetido a /articulos/{target}; su texto se conserva.");
                return true;
            });

        return notes;
    }

    private static bool IsLinkBlock(ContentBlockDto block, Func<string, string?> targetOf) => block switch
    {
        ContentCtaBlockDto c => targetOf(c.Url) is not null,
        ContentParagraphBlockDto p => IsMostlyLink(p.Text, targetOf),
        ContentCalloutBlockDto c => IsMostlyLink(c.Text, targetOf),
        ContentBulletListBlockDto l => l.Items.Count > 0 && l.Items.All(i => IsMostlyLink(i, targetOf)),
        ContentOrderedListBlockDto l => l.Items.Count > 0 && l.Items.All(i => IsMostlyLink(i, targetOf)),
        _ => false
    };

    private static bool IsMostlyLink(string? html, Func<string, string?> targetOf)
    {
        var found = false;
        var rest = ArticleFormValidator.RemoveAnchors(html, link =>
        {
            var toArticle = targetOf(link) is not null;
            found |= toArticle;
            return toArticle;
        }, keepText: false);

        return found && SlugGenerator.Slugify(GeneratedArticleText.Plain(rest))
            .Split('-', StringSplitOptions.RemoveEmptyEntries).Length <= MaxWordsAround;
    }

    /// <summary>Un anuncio automático se pinta ante su bloque; el bloque «Anuncio», en su propio sitio.</summary>
    private static bool IsNextToAd(IReadOnlyList<ContentBlockDto> blocks, IReadOnlySet<int> ads, int block) =>
        ads.Contains(block) || ads.Contains(block + 1) || (block > 0 && blocks[block - 1] is ContentAdBlockDto && ads.Contains(block - 1));

    private static void RemoveWithItsHeading(List<ContentBlockDto> blocks, int index)
    {
        blocks.RemoveAt(index);
        if (index == 0 || blocks[index - 1] is not ContentHeadingBlockDto heading) return;

        // «Te puede interesar» sin nada debajo: el siguiente es otro encabezado igual o superior, o no hay nada.
        var next = index < blocks.Count ? blocks[index] : null;
        if (next is null || next is ContentHeadingBlockDto following && following.Level <= heading.Level) blocks.RemoveAt(index - 1);
    }
}

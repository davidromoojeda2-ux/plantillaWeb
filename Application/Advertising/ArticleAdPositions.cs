using Application.DTOs.ContentBlocks;
using Domain.Entities;

namespace Application.Advertising;

/// <summary>
/// Dónde caen los anuncios dentro del cuerpo de un artículo. Lo usan la página pública, para pintarlos, y las reglas de
/// enlaces internos, para no poner uno pegado a un anuncio.
/// </summary>
public static class ArticleAdPositions
{
    /// <summary>
    /// Bloques ante los que se pinta un anuncio de verdad con la configuración vigente (o el propio bloque «Anuncio»).
    /// Vacío con la publicidad apagada o sin unidades.
    /// </summary>
    public static IReadOnlySet<int> Of(IReadOnlyList<ContentBlockDto> blocks, AdvertisingVersion advertising)
    {
        if (!advertising.AdsEnabled) return new HashSet<int>();

        return BodyAds(blocks, Units(AdPlacement.CuerpoArticulo), Units(AdPlacement.BloqueAnuncio))
            .Where(p => p.Value.Count > 0)
            .Select(p => p.Key)
            .ToHashSet();

        List<AdUnit> Units(AdPlacement placement) =>
            advertising.Config.Units.Where(u => u.Active && u.Placement == placement).ToList();
    }

    /// <summary>
    /// Bloque ante el que va el anuncio interior: la sección (h2) más cercana a la mitad del cuerpo,
    /// nunca la primera. <c>null</c> en artículos con menos de tres secciones.
    /// </summary>
    public static int? Middle(IReadOnlyList<ContentBlockDto> blocks)
    {
        var sections = Enumerable.Range(0, blocks.Count)
            .Where(i => blocks[i] is ContentHeadingBlockDto { Level: not 3 })
            .ToList();

        return sections.Count < 3
            ? null
            : sections.Skip(1).MinBy(i => Math.Abs(i - blocks.Count / 2.0));
    }

    private const int MaxAdBlocks = 3;

    /// <summary>
    /// Anuncios del cuerpo. Los bloques «Anuncio» mandan si hay unidades para ellos; si no, valen las
    /// unidades del cuerpo en su posición automática.
    /// </summary>
    public static IReadOnlyDictionary<int, IReadOnlyList<AdUnit>> BodyAds(
        IReadOnlyList<ContentBlockDto> blocks, IReadOnlyList<AdUnit> bodyUnits, IReadOnlyList<AdUnit> blockUnits)
    {
        if (blockUnits.Count > 0 && AdBlocks(blocks) is { Count: > 0 } marked)
            return marked.ToDictionary(i => i, _ => blockUnits);

        return BodyAds(blocks, bodyUnits);
    }

    /// <summary>Bloques «Anuncio» que se pintan: ni al principio, ni al final, ni dos sin contenido entre ellos.</summary>
    private static List<int> AdBlocks(IReadOnlyList<ContentBlockDto> blocks)
    {
        var result = new List<int>();
        var pending = -1;
        var hasContent = false;
        for (var i = 0; i < blocks.Count && result.Count < MaxAdBlocks; i++)
        {
            if (blocks[i] is ContentAdBlockDto)
            {
                if (!hasContent) continue;
                (pending, hasContent) = (i, false);
                continue;
            }

            hasContent = true;
            if (pending >= 0) result.Add(pending);
            pending = -1;
        }

        return result;
    }

    /// <summary>
    /// Unidades del cuerpo según el bloque que las sigue. Sin unidades queda la posición por defecto, vacía,
    /// que solo se ve en desarrollo. Un anuncio nunca cierra el artículo.
    /// </summary>
    public static IReadOnlyDictionary<int, IReadOnlyList<AdUnit>> BodyAds(
        IReadOnlyList<ContentBlockDto> blocks, IReadOnlyList<AdUnit> units)
    {
        var middle = Middle(blocks);
        if (units.Count == 0)
            return middle is { } empty ? new Dictionary<int, IReadOnlyList<AdUnit>> { [empty] = [] } : new Dictionary<int, IReadOnlyList<AdUnit>>();

        var paragraphs = Enumerable.Range(0, blocks.Count).Where(i => blocks[i] is ContentParagraphBlockDto).ToList();
        var result = new SortedDictionary<int, IReadOnlyList<AdUnit>>();
        foreach (var unit in units)
        {
            var position = unit.AfterParagraph is { } n
                ? n <= paragraphs.Count && paragraphs[n - 1] + 1 < blocks.Count ? paragraphs[n - 1] + 1 : null
                : middle;
            if (position is not { } at) continue;

            // Un párrafo fijo puede coincidir con la mitad: gana la primera y no se juntan dos anuncios.
            var there = result.GetValueOrDefault(at, []);
            if (!there.Any(unit.SharesDeviceWith)) result[at] = [.. there, unit];
        }

        return result;
    }
}

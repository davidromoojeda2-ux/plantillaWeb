using System.Text.RegularExpressions;
using Application.DTOs.ContentBlocks;
using Domain.Content;

namespace Application.Services;

/// <summary>
/// Busca experiencia contada como real: primera persona del plural («instalamos»), testimonios («nos contó») y casos con fecha
/// («una vivienda en Madrid instaló … en 2022»). Solo tiene sentido si el artículo no lleva un caso real aportado por una persona.
/// </summary>
public static class FabricatedExperienceDetector
{
    private const RegexOptions Options = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled;

    // Lista cerrada. Los verbos sueltos no cuentan tras «si» o «cuando»: «si instalamos 4 kWp, producimos…» es una explicación.
    private static readonly Regex Claims = new(
        @"\bhemos (?:instalado|medido|probado|comprobado|visitado|montado|contrastado)\b"
        + @"|(?<!\b(?:si|cuando|cuándo|mientras|donde|dónde|que|qué|como|cómo)\s(?:\w+\s){0,2})\b(?:instalamos|medimos(?! en\b)|probamos|comprobamos|visitamos|montamos|contrastamos|colocamos)\b"
        + @"|\b(?:instalé|probé|comprobé|monté|coloqué|contraté)\b"
        + @"|\b(?:a lo largo de|durante|en) (?:los|estos|muchos|todos estos)(?: últimos)? años,? hemos (?:detectado|aprendido|acompañado|ayudado|atendido|trabajado|visto (?:repetir|fallar|fallos|errores|casos|instalaciones))"
        + @"|\ben nuestra (?:instalación|vivienda|casa)\b"
        + @"|\bnuestra (?:propia )?experiencia\b"
        + @"|\b(?:casos?|ejemplos?) real(?:es)?\b"
        + @"|\bsegún (?:los )?datos de la instalación\b"
        + @"|\bnos (?:contó|contaron|explicó|explicaron|enseñó|enseñaron)\b"
        + @"|\bun[oa]? (?:de nuestr[oa]s )?(?:lector(?:a|es|as)?|client(?:e|a|es|as))\b(?=.{0,60}\b(?:nos|contó|explicó|instaló|compró|pagó|descubrió|tuvo)\b)",
        Options);

    /// <summary>
    /// Un sujeto concreto que instaló algo. Con un año en la misma frase, es un caso que se da por ocurrido. Con nombre propio («la empresa
    /// Iberdrola») o con su fuente («según…»), es una noticia que se puede comprobar.
    /// </summary>
    private static readonly Regex DatedCase = new(
        @"\b(?:un|una|el|la)\s+(?:vivienda|casa|chalet|piso|adosado|comunidad|edificio|familia|pareja|propietari[oa]|autónom[oa]|empresa|negocio|nave|taller|bar|restaurante|tienda|comercio|granja|finca)\b(?!\s+(?:(?-i:[A-ZÁÉÍÓÚÑ])|autónoma|valenciana|de madrid))"
        + @".{0,160}?\b(?:instal|mont|coloc|contrat|ahorr)(?:ó|aron)\b", Options);

    private static readonly Regex Year = new(@"(?:\b(?:en|de|del|desde|durante|hacia)\s+|\()(?:19|20)\d{2}\b(?!\s*(?:k?Wh?|€|euros?)\b)", Options);

    private static readonly Regex Sourced = new(@"\bsegún\b", Options);

    private static readonly Regex Hypothetical = new(
        @"\b(?:supongamos|supón|imagina|imaginemos|pongamos|hipotétic[oa]s?)\b", Options);

    public static IReadOnlyList<TextFinding> Find(string? title, string? summary, IReadOnlyList<ContentBlockDto> blocks) =>
        [.. GeneratedArticleText.Sentences(title, summary, blocks, IsClaim).Where(f => f.BlockIndex is not { } i || !IntroducesGap(blocks, i))];

    /// <summary>El encabezado de un hueco («Un caso real») anuncia lo que escribirá una persona: no cuenta nada todavía.</summary>
    private static bool IntroducesGap(IReadOnlyList<ContentBlockDto> blocks, int index) =>
        blocks[index] is ContentHeadingBlockDto && index + 1 < blocks.Count
        && GeneratedArticleText.MarkersOf(blocks[index + 1]).Any(PendingMarkers.IsExperience);

    // Un caso con fecha sigue siendo hipotético si lo dice una frase anterior del mismo texto («Imagina una casa… La vivienda instaló…»).
    private static bool IsClaim(string sentence, string text) =>
        !Hypothetical.IsMatch(sentence)
        && (Claims.IsMatch(sentence)
            || (DatedCase.IsMatch(sentence) && Year.IsMatch(sentence) && !Sourced.IsMatch(sentence) && !Hypothetical.IsMatch(text)));
}

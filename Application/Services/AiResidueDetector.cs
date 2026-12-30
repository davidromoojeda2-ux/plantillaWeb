using System.Text.RegularExpressions;
using Application.DTOs.Automation;

namespace Application.Services;

/// <summary>Un resto del asistente de IA: el texto exacto y dónde está («el resumen», «el bloque 4»).</summary>
public sealed record AiResidue(string Place, string Text);

/// <summary>
/// Busca en un artículo generado lo que delata que nadie lo ha limpiado: fórmulas del asistente («espero que te sirva»),
/// menciones a sí mismo («como modelo de lenguaje») y marcadores entre corchetes sin rellenar.
/// </summary>
public static class AiResidueDetector
{
    private const RegexOptions Options = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled;

    // Cada fórmula se pide completa: «no tengo acceso a» o «aquí tienes la» también salen en frases normales.
    private static readonly Regex Phrases = new(
        @"\b(?:"
        + @"como (?:un )?modelo de lenguaje"
        + @"|como (?:una )?(?:ia|inteligencia artificial),? no (?:puedo|tengo|dispongo)"
        + @"|soy (?:un modelo de lenguaje|una (?:ia|inteligencia artificial))"
        + @"|aquí (?:tienes|te dejo|está) (?:el|la|tu|un|una) (?:artículo|texto|borrador|versión|contenido|json)"
        + @"|espero que (?:est[ea] \w+ )?(?:te|le|os|les) (?:sirva|ayude|resulte|guste|haya|sea)"
        + @"|no tengo acceso a (?:internet|información (?:actualizada|en tiempo real)|datos (?:actualizados|en tiempo real))"
        + @"|(?:hasta )?mi última actualización de (?:datos|conocimientos?)"
        + @"|si (?:quieres|lo deseas|necesitas|prefieres),? puedo (?:ampliar|ajustar|adaptar|reescribir|añadir|ayudarte)"
        + @")\b", Options);

    private static readonly Regex Brackets = new(@"\[(?<inside>[^\[\]\n]{2,80})\]", RegexOptions.Compiled);

    // Lo que sí puede ir entre corchetes: [sic], una unidad en la cabecera de una tabla ([kWh], [€/kWh]) y las marcas
    // pendientes del cambio redaccion-con-experiencia, que se ponen a propósito para la persona que revisa.
    private static readonly Regex Allowed = new(
        @"^(?:(?i:sic)"
        + @"|(?:€/)?[kMG]?(?:Wh|Wp|W|VA|V|Ah|A|m²|m2|°C|ºC)(?:/\S+)?"
        + @"|(?:EXPERIENCIA|DATO|FUENTE) PENDIENTE:.*)$", RegexOptions.CultureInvariant | RegexOptions.Compiled);

    public static IReadOnlyList<AiResidue> Find(GeneratedArticle article) =>
        GeneratedArticleText.Of(article)
            .SelectMany(field => In(field.Text).Select(text => new AiResidue(field.Place, text)))
            .Distinct()
            .ToList();

    private static IEnumerable<string> In(string text) =>
        Phrases.Matches(text).Select(m => m.Value)
            .Concat(Brackets.Matches(text)
                .Where(m => m.Groups["inside"].Value is var inside && inside.Any(char.IsLetter) && !Allowed.IsMatch(inside.Trim()))
                .Select(m => m.Value));
}

using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Domain.Content;

/// <summary>
/// Datos personales con un formato reconocible: correos, teléfonos españoles, DNI o NIE y CUPS. Dice el tipo, nunca el dato, para
/// que los avisos no lo repitan. Los números de atención al cliente (80X y 90X) no son de una persona.
/// </summary>
public static partial class PersonalData
{
    private const string DniLetters = "TRWAGMYFPDXBNJZSQVHLCKE";

    // Delante de la arroba basta un carácter: solo importa si hay un correo, y leer el nombre entero repite el trabajo hasta 64 veces por carácter.
    [GeneratedRegex(@"[\w.+-](?:@|\s{1,2}@\s{1,2}|\s{0,2}[\[(]\s?(?i:at|arroba)\s?[\])]\s{0,2})[\w-]{1,63}(?:\.[\w-]{2,63}){1,4}", RegexOptions.CultureInvariant)]
    private static partial Regex Email();

    // Nueve cifras, agrupadas como sea, también dos números seguidos («612345678/913456789»). No lo son una fecha, un rango («7.500 - 10.500») ni una cantidad con su unidad («600.000.000 €»).
    [GeneratedRegex(
        @"(?<![0-9]|[0-9][.,/-])(?:(?:\+|00)?34[\s()./-]{0,3})?(?![0-9]{1,2}[/.-][0-9]{1,2}[/.-](?:19|20)[0-9]{2})(?![0-9]{1,3}[.\s][0-9]{3}\s{0,2}[/-]\s{0,2}[0-9]{1,3}[.\s][0-9]{3}(?![0-9]))(?<number>[6-9](?:[\s()./·-]{0,3}[0-9]){8})(?![0-9]|[.:/-][0-9](?!(?:[\s()./·-]{0,3}[0-9]){8}(?![0-9])))(?!(?:,[0-9]+)?\s*(?:de\s)?(?:€|%|mill|euros?\b|EUR\b|[kMGT]?Wh?p?\b|[kM]?VA\b|(?:kilo|mega|giga)?vatios?\b|toneladas?\b|kilos?\b|kg\b|litros?\b|habitantes\b|hogares\b|viviendas\b))",
        RegexOptions.CultureInvariant)]
    private static partial Regex Phone();

    // Una letra minúscula suelta detrás de ocho cifras puede ser una palabra o una unidad («y», «a», «m»): esas solo cuentan pegadas o con guion.
    [GeneratedRegex(@"(?<![0-9]|[0-9][.,])(?<number>[0-9](?:[\s.]?[0-9]){7})(?:[\s.-]{0,3}(?<letter>[A-Zbcfjnpqrxz])|\s?-?\s?(?<=[0-9-]\s?)(?<letter>[a-z]))\b", RegexOptions.CultureInvariant)]
    private static partial Regex Dni();

    [GeneratedRegex(@"\b(?<first>[XYZxyz])[\s.-]{0,3}(?<number>[0-9](?:[\s.]?[0-9]){6})[\s.-]{0,3}(?<letter>[A-Za-z])\b", RegexOptions.CultureInvariant)]
    private static partial Regex Nie();

    [GeneratedRegex(@"\bES(?:[\s.-]{0,3}[0-9]){16}[\s.-]{0,3}[A-Z]{2}(?:[\s.-]?[0-9][A-Z])?\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Cups();

    /// <summary>Los tipos que hay en el texto, sin repetir, con su artículo («un teléfono»).</summary>
    public static IReadOnlyList<string> KindsIn(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return [];
        text = Simplify(text);

        var kinds = new List<string>();
        if (Email().IsMatch(text)) kinds.Add("un correo electrónico");
        if (Phone().Matches(text).Any(IsPersonal)) kinds.Add("un teléfono");
        if (Dni().Matches(text).Any(HasValidLetter) || Nie().Matches(text).Any(HasValidLetter)) kinds.Add("un DNI o NIE");
        if (Cups().IsMatch(text)) kinds.Add("un CUPS");
        return kinds;
    }

    /// <summary>Quita los caracteres invisibles y pasa a cifras y guiones corrientes los de otros alfabetos o tipografías.</summary>
    private static string Simplify(string text)
    {
        var simple = new StringBuilder(text.Length);
        foreach (var c in text)
        {
            if (char.IsAscii(c))
            {
                simple.Append(c);
                continue;
            }

            switch (char.GetUnicodeCategory(c))
            {
                case UnicodeCategory.Format: break;
                case UnicodeCategory.DecimalDigitNumber: simple.Append((char)('0' + CharUnicodeInfo.GetDecimalDigitValue(c))); break;
                case UnicodeCategory.DashPunctuation: simple.Append('-'); break;
                default: simple.Append(c == '\u2212' ? '-' : c); break; // el signo menos
            }
        }
        return simple.ToString();
    }

    private static string DigitsOf(Match match) => string.Concat(match.Groups["number"].Value.Where(char.IsAsciiDigit));

    private static bool IsPersonal(Match match) => DigitsOf(match) is not (['8' or '9', '0', ..]);

    private static bool HasValidLetter(Match match)
    {
        var digits = DigitsOf(match);
        if (match.Groups["first"].Success) digits = "XYZ".IndexOf(char.ToUpperInvariant(match.Groups["first"].Value[0])) + digits;
        return DniLetters[int.Parse(digits, CultureInfo.InvariantCulture) % DniLetters.Length] == char.ToUpperInvariant(match.Groups["letter"].Value[0]);
    }
}

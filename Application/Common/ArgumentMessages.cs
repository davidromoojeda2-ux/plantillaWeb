using System.Text.RegularExpressions;

namespace Application.Common;

/// <summary>Las guardas del dominio lanzan <see cref="ArgumentException"/>, y .NET añade al mensaje el nombre del parámetro.</summary>
public static partial class ArgumentMessages
{
    /// <summary>El mensaje tal como se escribió, sin <c>(Parameter 'x')</c> ni el valor recibido: es lo que lee la persona.</summary>
    public static string PlainMessage(this ArgumentException exception) => Suffix().Replace(exception.Message, string.Empty);

    [GeneratedRegex(@"\s*\(Parameter '[^']*'\).*$", RegexOptions.Singleline)]
    private static partial Regex Suffix();
}

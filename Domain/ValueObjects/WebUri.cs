namespace Domain.ValueObjects;

/// <summary>
/// Direcciones web escritas por una persona. Es el único sitio donde se debe interpretar un enlace como
/// «absoluto»: en Linux, <c>Uri.TryCreate("/ruta", UriKind.Absolute)</c> da una dirección <c>file://</c>, y en
/// Windows no. Producción corre en Linux; el desarrollo, en Windows.
/// </summary>
public static class WebUri
{
    /// <summary>
    /// Lo mismo que <see cref="Uri.TryCreate(string?, UriKind, out Uri?)"/> con <see cref="UriKind.Absolute"/>, pero una
    /// ruta del sitio (que empieza por «/» o «\») nunca es absoluta, en cualquier sistema operativo.
    /// </summary>
    public static bool TryCreateAbsolute(string? value, out Uri uri)
    {
        if (string.IsNullOrWhiteSpace(value) || value[0] is '/' or '\\')
        {
            uri = null!;
            return false;
        }

        return Uri.TryCreate(value, UriKind.Absolute, out uri!);
    }
}

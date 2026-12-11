using PdfSharp.Fonts;

namespace Infrastructure.Solar.Report;

/// <summary>Sirve Inter desde el ensamblado: la imagen de Docker no trae fuentes.</summary>
internal sealed class InterFontResolver : IFontResolver
{
    public const string Family = "Inter";

    private const string Regular = "Inter-Regular";
    private const string Bold = "Inter-Bold";

    public FontResolverInfo? ResolveTypeface(string familyName, bool isBold, bool isItalic) =>
        familyName == Family ? new FontResolverInfo(isBold ? Bold : Regular) : null;

    public byte[]? GetFont(string faceName)
    {
        using var resource = typeof(InterFontResolver).Assembly.GetManifestResourceStream($"Infrastructure.Solar.Report.{faceName}.ttf")
            ?? throw new InvalidOperationException($"Falta la fuente {faceName} en el ensamblado.");
        using var buffer = new MemoryStream();
        resource.CopyTo(buffer);
        return buffer.ToArray();
    }
}

using Domain.Content;
using Domain.ContentBlocks;
using Domain.ValueObjects;

namespace ContenidoBloques.Tests;

/// <summary>Marcas de contenido pendiente dentro del texto (cambio redaccion-con-experiencia).</summary>
public class MarcasPendientesTests
{
    private const string Marca = "[DATO PENDIENTE: precio medio con fuente]";

    private static RichText Rich(string text) => RichText.Create($"<strong>{text}</strong>", text);
    private static PlainText Plain(string text) => PlainText.Create(text);

    [Theory]
    [InlineData("[EXPERIENCIA PENDIENTE: caso de una avería del inversor]")]
    [InlineData("[DATO PENDIENTE: precio medio]")]
    [InlineData("[FUENTE PENDIENTE: BOE de la ayuda]")]
    [InlineData("[DATO PENDIENTE:]")]
    [InlineData("[ DATO  PENDIENTE : precio]")]
    public void Reconoce_las_tres_formulas(string marca) =>
        Assert.Equal([marca], PendingMarkers.In($"Antes {marca} después."));

    [Theory]
    [InlineData("[sic]")]
    [InlineData("[€/kWh]")]
    [InlineData("[dato pendiente: en minúsculas]")]
    [InlineData("[DATO PENDIENTE sin dos puntos]")]
    [InlineData("DATO PENDIENTE: sin corchetes")]
    [InlineData("[PRECIO PENDIENTE: otra fórmula]")]
    [InlineData(null)]
    public void Otros_corchetes_no_son_marcas(string? text) => Assert.Empty(PendingMarkers.In(text));

    [Fact]
    public void Una_marca_sin_cerrar_tambien_bloquea() =>
        Assert.Equal(["[DATO PENDIENTE: precio medio"], PendingMarkers.In("Cuesta [DATO PENDIENTE: precio medio"));

    [Fact]
    public void Cuenta_cada_marca_de_un_mismo_texto() =>
        Assert.Equal(2, PendingMarkers.In("[DATO PENDIENTE: uno] y [FUENTE PENDIENTE: dos]").Count);

    public static TheoryData<ContentBlock> BloquesConMarca() =>
    [
        new ContentParagraphBlock { Text = Rich(Marca) },
        new ContentHeadingBlock { Text = Plain(Marca) },
        new ContentOrderedListBlock { Items = [Rich("uno"), Rich(Marca)] },
        new ContentBulletListBlock { Items = [Rich("uno"), Rich(Marca)] },
        new ContentQuoteBlock { Text = Rich(Marca) },
        new ContentQuoteBlock { Text = Rich("cita"), Attribution = Plain(Marca) },
        new ContentCalloutBlock { Text = Rich(Marca) },
        new ContentCalloutBlock { Text = Rich("nota"), Title = Plain(Marca) },
        new ContentImageBlock { Alt = Plain(Marca) },
        new ContentImageBlock { Caption = Plain(Marca) },
        new ContentImageBlock { Credit = Plain(Marca) },
        new ContentDocumentBlock { Title = Plain(Marca) },
        new ContentDocumentBlock { Description = Plain(Marca) },
        new ContentTableBlock { Headers = [Plain(Marca)] },
        new ContentTableBlock { Headers = [Plain("a")], Rows = [[Plain(Marca)]] },
        new ContentTableBlock { Caption = Plain(Marca) },
        new ContentCodeBlock { Code = Plain(Marca) },
        new ContentFaqBlock { Questions = [new ContentFaqItem { Question = Plain(Marca) }] },
        new ContentFaqBlock { Questions = [new ContentFaqItem { Answer = Rich(Marca) }] },
        new ContentCtaBlock { Title = Plain(Marca) },
        new ContentCtaBlock { Text = Plain(Marca) },
        new ContentCtaBlock { ButtonText = Plain(Marca) },
        new ContentVideoBlock { Title = Plain(Marca) }
    ];

    [Theory]
    [MemberData(nameof(BloquesConMarca), DisableDiscoveryEnumeration = true)]
    public void Busca_en_todos_los_textos_de_cada_tipo_de_bloque(ContentBlock block) =>
        Assert.Equal([Marca], PendingMarkers.In([block]));

    [Fact]
    public void Los_bloques_sin_texto_no_tienen_marcas() =>
        Assert.Empty(PendingMarkers.In([new ContentDividerBlock(), new ContentAdBlock()]));
}

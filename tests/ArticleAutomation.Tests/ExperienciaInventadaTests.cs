using Application.DTOs.ContentBlocks;
using Application.Services;

namespace ArticleAutomation.Tests;

/// <summary>
/// Experiencia contada como real sin nadie detrás. El 30/12/2026 se pasó el detector por el título, el resumen y el cuerpo de los 70
/// artículos publicados: salieron las doce frases de <see cref="Reales"/>, en siete artículos. Todas presentan experiencia o casos como
/// reales; no hubo falsos positivos.
/// </summary>
public class ExperienciaInventadaTests
{
    private static string[] Found(string html) =>
        [.. FabricatedExperienceDetector.Find("Título del artículo", "Resumen", [new ContentParagraphBlockDto { Text = html }]).Select(f => f.Quote)];

    public static TheoryData<string> Reales =>
    [
        "Una vivienda unifamiliar en Madrid instaló 3 kWp de potencia solar en 2022.",
        "Una comunidad de propietarios en Barcelona instaló 10 kWp en la cubierta del edificio en 2023.",
        "Una nave industrial en Valencia instaló 50 kWp en 2021 para autoconsumo.",
        "Rentabilidad de las placas solares: ejemplos reales",
        "Analizaremos desde el funcionamiento básico de la aerotermia hasta los incentivos disponibles, pasando por casos reales.",
        "Ejemplos concretos: casos reales de daños por meteorología",
        "Ejemplos prácticos: casos reales de siniestros cubiertos",
        "Según datos de la instalación, la producción anual se estimó en 4.200 kWh.",
        "A lo largo de nuestra experiencia acompañando a lectores en Baleares, hemos detectado algunos errores.",
        "A lo largo de los años hemos visto repetirse algunos fallos.",
        "Para entender mejor cómo se aplica, veamos tres casos reales.",
        "Ejemplos reales de rentabilidad en distintos escenarios"
    ];

    [Theory, MemberData(nameof(Reales))]
    public void Los_textos_reales_de_la_auditoria_se_detectan(string text) => Assert.NotEmpty(Found(text));

    [Theory]
    [InlineData("Instalamos las placas en junio.")]
    [InlineData("Hemos probado cuatro inversores durante un mes.")]
    [InlineData("Medimos el consumo de la nevera.")]
    [InlineData("Un lector de Getafe nos contó que su inversor fallaba.")]
    [InlineData("Nos contó que la factura no bajaba.")]
    [InlineData("Es un caso real de una avería.")]
    [InlineData("Instalé las placas en junio.")]
    [InlineData("Colocamos ocho placas en el tejado.")]
    [InlineData("En nuestra instalación cambiamos el inversor.")]
    [InlineData("Imagina el ahorro. Instalamos las placas en junio.")]
    [InlineData("Una vivienda en Madrid instaló 3 kWp (2022).")]
    public void La_primera_persona_y_los_testimonios_se_detectan(string text) => Assert.NotEmpty(Found(text));

    [Theory]
    [InlineData("Supongamos una casa en Madrid con 80 € de luz al mes.")]
    [InlineData("Supongamos que una vivienda en Madrid instaló 3 kWp en 2022.")]
    [InlineData("Si instalamos 4 kWp en un tejado orientado al sur, producimos unos 6.000 kWh al año.")]
    [InlineData("El acuerdo debe incluir los elementos que hemos visto.")]
    [InlineData("Un lector de tarjetas no sirve para esto.")]
    [InlineData("El instalador instaló el contador que pide la norma.")]
    [InlineData("España instaló 7 GW de autoconsumo en 2022.")]
    [InlineData("En los últimos años hemos visto cómo baja el precio de las placas.")]
    [InlineData("La Comunidad de Madrid instaló 1.200 puntos de recarga en 2023.")]
    [InlineData("La Comunidad Valenciana instaló 300 MW en 2023.")]
    [InlineData("La empresa Iberdrola instaló 500 MW en 2023.")]
    [InlineData("Una empresa de Sevilla instaló 5 MW en 2023, según su informe anual.")]
    [InlineData("¿Por qué instalamos placas solares?")]
    [InlineData("Así sabes cómo medimos el consumo.")]
    [InlineData("La energía la medimos en kWh.")]
    [InlineData("Imagina una casa en Madrid. La vivienda instaló 3 kWp en 2022 y ahorra 300 € al año.")]
    [InlineData("Una familia que contrató 2000 kWh al año paga menos.")]
    [InlineData("[EXPERIENCIA PENDIENTE: caso real con la situación, el problema, la solución, el resultado y la lección]")]
    [InlineData("[EXPERIENCIA PENDIENTE: una vivienda que instaló 5 kWp en 2023]")]
    [InlineData("Mira la <a href=\"/articulos/rentabilidad\">rentabilidad de las placas solares con ejemplos reales</a>.")]
    public void Un_ejemplo_hipotetico_o_un_texto_normal_no_se_detecta(string text) => Assert.Empty(Found(text));

    [Theory]
    [InlineData("[EXPERIENCIA PENDIENTE: una vivienda con batería]", 0)]
    [InlineData("Un vecino ahorra 300 €.", 1)]
    public void El_encabezado_de_un_hueco_puede_anunciar_un_caso_real(string next, int found) =>
        Assert.Equal(found, FabricatedExperienceDetector.Find("Título", "Resumen",
            [new ContentHeadingBlockDto { Level = 2, Text = "Un caso real" }, new ContentParagraphBlockDto { Text = next }]).Count);

    [Fact]
    public void Cada_hallazgo_dice_donde_esta_y_cita_la_frase_entera()
    {
        var found = FabricatedExperienceDetector.Find("Ahorro con casos reales", "Resumen",
        [
            new ContentParagraphBlockDto { Text = "Texto normal." },
            new ContentBulletListBlockDto { Items = ["Uno.", "Es barato. Instalamos las placas en <strong>junio</strong>. Funciona."] }
        ]);

        Assert.Equal(
            [("el título", (int?)null, "Ahorro con casos reales"), ("el bloque 2", 1, "Instalamos las placas en junio.")],
            found.Select(f => (f.Place, f.BlockIndex, f.Quote)));
    }
}

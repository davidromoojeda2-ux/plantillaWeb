using Domain.Content;
using Domain.Exceptions;
using Domain.ValueObjects;

namespace CasosDeUso.Tests.Medios;

/// <summary>Reglas de dominio de la biblioteca de medios (cambio <c>fase-7-biblioteca-medios</c>).</summary>
public class DominioDeMediosTests
{
    [Theory]
    [InlineData(0, 0)]
    [InlineData(30, 20)]
    [InlineData(100, 100)]
    public void Un_punto_focal_entre_0_y_100_es_valido(int x, int y)
    {
        var focal = FocalPoint.Create(x, y);

        Assert.Equal((x, y), (focal.X, focal.Y));
    }

    [Theory]
    [InlineData(-1, 50)]
    [InlineData(50, 101)]
    public void Un_punto_focal_fuera_de_rango_se_rechaza(int x, int y) =>
        Assert.Throws<DomainValidationException>(() => FocalPoint.Create(x, y));

    [Fact]
    public void Las_etiquetas_se_recortan_pasan_a_minusculas_y_no_se_repiten()
    {
        var tags = MediaTags.Normalize([" Solar ", "BATERÍAS", "solar", "", "  "]);

        Assert.Equal(["solar", "baterías"], tags);
    }

    [Fact]
    public void Sin_etiquetas_la_lista_queda_vacia() => Assert.Empty(MediaTags.Normalize(null));

    [Fact]
    public void No_admite_mas_de_20_etiquetas()
    {
        var tags = Enumerable.Range(1, MediaTags.MaxTags + 1).Select(i => $"etiqueta {i}");

        Assert.Throws<DomainValidationException>(() => MediaTags.Normalize(tags));
        Assert.Equal(MediaTags.MaxTags, MediaTags.Normalize(tags.Take(MediaTags.MaxTags)).Count);
    }

    [Fact]
    public void Una_etiqueta_no_pasa_de_40_caracteres()
    {
        Assert.Single(MediaTags.Normalize([new string('a', MediaTags.MaxLength)]));
        Assert.Throws<DomainValidationException>(() => MediaTags.Normalize([new string('a', MediaTags.MaxLength + 1)]));
    }

    [Theory]
    [InlineData("", "IMG_2034.jpg")]
    [InlineData("   ", "IMG_2034.jpg")]
    [InlineData("IMG_2034.jpg", "IMG_2034.jpg")]
    [InlineData("IMG_2034", "IMG_2034.jpg")]
    [InlineData("img 2034", "IMG_2034.jpg")]
    [InlineData("panel-solar-tejado", "panel solar tejado.png")]
    [InlineData("Panel solar tejado.PNG", "panel_solar_tejado.png")]
    public void El_texto_alternativo_es_automatico_si_esta_vacio_o_es_el_nombre_del_archivo(string alt, string fileName) =>
        Assert.True(ImageAlt.IsAutomatic(alt, fileName));

    [Theory]
    [InlineData("Paneles solares en el tejado de una vivienda", "IMG_2034.jpg")]
    [InlineData("Paneles.solares", "paneles.jpg")]
    public void Un_texto_escrito_por_una_persona_no_es_automatico(string alt, string fileName) =>
        Assert.False(ImageAlt.IsAutomatic(alt, fileName));

    [Fact]
    public void Gana_el_texto_del_bloque_si_lo_escribio_una_persona() =>
        Assert.Equal("Texto del bloque", ImageAlt.Resolve("Texto del bloque", "Texto de la biblioteca", "a.jpg"));

    [Fact]
    public void Si_el_del_bloque_es_automatico_gana_el_de_la_biblioteca() =>
        Assert.Equal("Texto de la biblioteca", ImageAlt.Resolve("a", "Texto de la biblioteca", "a.jpg"));

    [Theory]
    [InlineData("a", "a.jpg", "a")]
    [InlineData("", "a.jpg", "a.jpg")]
    [InlineData("", "", "")]
    public void Si_ninguno_es_de_una_persona_gana_el_primero_que_no_este_vacio(string block, string library, string expected) =>
        Assert.Equal(expected, ImageAlt.Resolve(block, library, "a.jpg"));

    // ─── Imagen renombrada: el nombre con el que se subió sigue siendo «automático» ───

    private const string UploadKey = "images/2025/03/img_2034-ab12cd34-800.webp";

    [Fact]
    public void El_nombre_de_subida_sale_de_la_clave_de_las_variantes() =>
        Assert.Equal(["placas-tejado.jpg", "img_2034"], ImageAlt.Names("placas-tejado.jpg", [UploadKey]));

    [Fact]
    public void Una_clave_que_no_tiene_la_forma_de_subida_no_da_nombre() =>
        Assert.Equal(["a.jpg"], ImageAlt.Names("a.jpg", ["images/otra-cosa.webp", "", null]));

    [Fact]
    public void Tras_renombrar_el_nombre_antiguo_sigue_siendo_automatico()
    {
        var names = ImageAlt.Names("placas-tejado.jpg", [UploadKey]);

        Assert.True(ImageAlt.IsAutomatic("IMG_2034", names));
        Assert.True(ImageAlt.IsAutomatic("IMG_2034.jpg", names));
        Assert.False(ImageAlt.IsAutomatic("Placas solares sobre un tejado de tejas", names));
    }

    [Fact]
    public void Tras_renombrar_gana_el_texto_bueno_de_la_biblioteca_sobre_el_nombre_antiguo_del_bloque() =>
        Assert.Equal(
            "Placas solares sobre un tejado de tejas",
            ImageAlt.Resolve("IMG_2034", "Placas solares sobre un tejado de tejas", ImageAlt.Names("placas-tejado.jpg", [UploadKey])));

    [Fact]
    public void El_nombre_de_subida_pierde_las_tildes_y_el_texto_se_compara_con_la_misma_limpieza() =>
        Assert.True(ImageAlt.IsAutomatic("Cámara (1)", ImageAlt.Names("otra.jpg", ["images/2025/03/c-mara-1-ab12cd34-400.webp"])));
}

using Application.Seo;

namespace CasosDeUso.Tests.Seo;

public class SeoRulesTests
{
    private static readonly DateTime Now = new(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);

    private static readonly InternalLinks Linked = new(["otro"], [], 1);

    private static SeoContent Healthy() => new(
        Title: new string('t', 30),
        Summary: new string('r', 100),
        HasCover: true,
        CoverMissingAlt: false,
        ImageCount: 1,
        ImagesMissingAlt: 0,
        HasCategory: true,
        HasHeadings: true,
        WordCount: 400,
        UpdatedAt: Now,
        Links: Linked);

    private static IReadOnlyList<string> CodesOf(SeoContent content) =>
        SeoRules.Check(content, Now).Select(i => i.Code).ToList();

    [Fact]
    public void Un_contenido_sano_no_tiene_avisos() => Assert.Empty(SeoRules.Check(Healthy(), Now));

    [Fact]
    public void Avisa_de_un_titulo_de_menos_de_20_caracteres() =>
        Assert.Equal([SeoRules.TitleShort], CodesOf(Healthy() with { Title = new string('t', 19) }));

    [Fact]
    public void Un_titulo_vacio_no_cuenta_como_corto() =>
        Assert.Empty(CodesOf(Healthy() with { Title = "" }));

    // La regla usa la misma medida que la vista previa de Google: píxeles, no caracteres.
    [Theory]
    [InlineData("mmmmmmmmmmmmmmmmmmmmmmmmmmmm", false)]
    [InlineData("mmmmmmmmmmmmmmmmmmmmmmmmmmmmm", true)]
    [InlineData("Cómo leer el certificado y la factura de la luz sin líos", false)]
    [InlineData("Normativa de autoconsumo: cambios que debes conocer", true)]
    public void Avisa_con_gravedad_informativa_si_el_sufijo_no_cabe_en_la_vista_previa(string title, bool warns)
    {
        var issues = SeoRules.Check(Healthy() with { Title = title }, Now);

        Assert.Equal(warns, issues.Any(i => i.Code == SeoRules.TitleSuffixCut && i.Severity == SeoSeverity.Info));
        Assert.Equal(warns, SearchSnippet.Title(title + SeoRules.TitleSuffix).Truncated);
        Assert.DoesNotContain(issues, i => i.Code == SeoRules.TitleLong);
    }

    [Fact]
    public void Avisa_del_reparto_de_enlaces_una_vez_por_tipo()
    {
        var issues = SeoRules.Check(Healthy() with
        {
            LinkPlacement =
            [
                new(4, LinkPlacementRule.NextToAd, true, "a"),
                new(6, LinkPlacementRule.TooMany, true, "b"),
                new(8, LinkPlacementRule.Repeated, false, "c")
            ]
        }, Now);

        Assert.Equal([(SeoRules.LinkBlocks, SeoSeverity.Warning), (SeoRules.RepeatedLink, SeoSeverity.Info)],
            issues.Select(i => (i.Code, i.Severity)));
        Assert.Contains("el bloque 5 (a «a») sobra porque queda pegado a un anuncio (hay 2 bloques así).", issues[0].Message);
        Assert.Contains("más de una vez a «c». Deja el primero.", issues[1].Message);
    }

    [Fact]
    public void Un_titulo_largo_no_repite_el_aviso_del_sufijo() =>
        Assert.Equal([SeoRules.TitleLong], CodesOf(Healthy() with { Title = new string('t', 66) }));

    [Fact]
    public void Un_resumen_vacio_es_un_error_con_el_texto_de_siempre()
    {
        var issue = Assert.Single(SeoRules.Check(Healthy() with { Summary = "" }, Now));

        Assert.Equal((SeoRules.SummaryMissing, SeoSeverity.Error, "Summary"), (issue.Code, issue.Severity, issue.Field));
        Assert.Equal("Resumen de 0 caracteres (recomendado entre 70 y 160).", issue.Message);
    }

    [Fact]
    public void Avisa_de_una_portada_sin_texto_alternativo() =>
        Assert.Equal([SeoRules.CoverAlt], CodesOf(Healthy() with { CoverMissingAlt = true }));

    [Fact]
    public void Un_enlace_roto_es_un_error_que_dice_cual_es()
    {
        var issue = Assert.Single(SeoRules.Check(Healthy() with { Links = new(["otro"], ["/articulos/borrado"], 1) }, Now));

        Assert.Equal((SeoRules.BrokenLink, SeoSeverity.Error), (issue.Code, issue.Severity));
        Assert.Contains("/articulos/borrado", issue.Message);
    }

    [Fact]
    public void Un_enlace_a_un_servidor_local_es_un_error_que_dice_cual_es_y_cuantos_hay()
    {
        var links = Linked with { Local = ["http://localhost:5034/articulos/a", "http://localhost:5034/articulos/b"] };

        var issue = Assert.Single(SeoRules.Check(Healthy() with { Links = links }, Now));

        Assert.Equal((SeoRules.LocalLink, SeoSeverity.Error, "contentBlocksEditor"), (issue.Code, issue.Severity, issue.Field));
        Assert.Contains("http://localhost:5034/articulos/a", issue.Message);
        Assert.Contains("2 enlaces", issue.Message);
    }

    [Fact]
    public void Una_fuente_a_la_portada_de_un_dominio_es_un_aviso_informativo()
    {
        var links = Linked with { SourceRoots = ["https://www.idae.es/"] };

        var issue = Assert.Single(SeoRules.Check(Healthy() with { Links = links }, Now));

        Assert.Equal((SeoRules.SourceRoot, SeoSeverity.Info), (issue.Code, issue.Severity));
        Assert.Contains("www.idae.es", issue.Message);
    }

    [Fact]
    public void Avisa_si_no_enlaza_ningun_articulo() =>
        Assert.Equal([SeoRules.NoInternalLinks], CodesOf(Healthy() with { Links = new([], [], 1) }));

    [Fact]
    public void Con_un_enlace_roto_no_dice_ademas_que_no_tiene_enlaces() =>
        Assert.Equal([SeoRules.BrokenLink], CodesOf(Healthy() with { Links = new([], ["/articulos/borrado"], 1) }));

    [Fact]
    public void Avisa_si_ningun_articulo_lo_enlaza() =>
        Assert.Equal([SeoRules.NotLinked], CodesOf(Healthy() with { Links = new(["otro"], [], 0) }));

    [Fact]
    public void Si_no_se_sabe_quien_lo_enlaza_no_avisa() =>
        Assert.Empty(CodesOf(Healthy() with { Links = new(["otro"], [], null) }));

    [Fact]
    public void Un_articulo_nuevo_no_esta_desactualizado() =>
        Assert.Empty(CodesOf(Healthy() with { UpdatedAt = null }));

    [Fact]
    public void Los_campos_son_los_que_entiende_el_formulario()
    {
        var content = Healthy() with
        {
            Title = "corto", Summary = "", HasCover = false, ImageCount = 0, HasCategory = false, HasHeadings = false, WordCount = 1
        };

        var fields = SeoRules.Check(content, Now).Select(i => i.Field).Distinct().Order(StringComparer.Ordinal).ToList();

        Assert.Equal(["Summary", "categorySelect", "contentBlocksEditor", "coverImageUrlInput", "titleInput"], fields);
    }

    [Fact]
    public void Cada_aviso_tiene_un_tipo_para_filtrar()
    {
        var content = Healthy() with
        {
            Title = "corto", Summary = "", HasCover = false, ImageCount = 0, ImagesMissingAlt = 1, CoverMissingAlt = true,
            HasCategory = false, HasHeadings = false, WordCount = 1, UpdatedAt = Now.AddYears(-2),
            Links = new([], ["/articulos/x"], 0, ["http://localhost/x"], ["https://www.idae.es/"])
        };

        var known = SeoRules.Types.Select(t => t.Code).ToHashSet();

        Assert.All(SeoRules.Check(content, Now), i => Assert.Contains(i.Code, known));
    }

    [Theory]
    [InlineData(1, "1 marca")]
    [InlineData(3, "3 marcas")]
    public void Avisa_del_contenido_pendiente_con_el_numero_de_marcas(int markers, string expected)
    {
        var issue = Assert.Single(SeoRules.Check(Healthy() with { PendingMarkers = markers }, Now));

        Assert.Equal((SeoRules.PendingContent, SeoSeverity.Error, "contentBlocksEditor"), (issue.Code, issue.Severity, issue.Field));
        Assert.Contains(expected, issue.Message);
        Assert.Contains(SeoRules.Types, t => t.Code == SeoRules.PendingContent);
    }
}

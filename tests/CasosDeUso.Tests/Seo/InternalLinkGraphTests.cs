using Application.DTOs.ContentBlocks;
using Application.Seo;
using Domain.Entities;
using static CasosDeUso.Tests.Seo.SeoTestData;

namespace CasosDeUso.Tests.Seo;

public class InternalLinkGraphTests
{
    private static readonly Uri Site = new("https://unautonomo.com");

    private static InternalLinks LinksOf(Article article, IEnumerable<Article> others, IEnumerable<Redirect>? redirects = null, Uri? site = null) =>
        new InternalLinkGraph([article, .. others], redirects ?? [], site ?? Site).Of(article);

    [Theory]
    [InlineData("/articulos/destino")]
    [InlineData("https://unautonomo.com/articulos/destino")]
    [InlineData("https://www.unautonomo.com/articulos/destino")]
    [InlineData("/articulos/destino/")]
    [InlineData("/articulos/destino#precio")]
    [InlineData("/articulos/destino?utm_source=boletin")]
    [InlineData("/Articulos/destino")]
    [InlineData("http://unautonomo.com/articulos/destino")]
    [InlineData("http://www.unautonomo.com/articulos/destino#precio")]
    [InlineData("destino")]
    [InlineData("../articulos/destino")]
    [InlineData("https://UNAUTONOMO.com/articulos/destino")]
    public void Reconoce_un_enlace_al_articulo_escrito_de_cualquier_forma(string href)
    {
        var links = LinksOf(Published("origen", Link(href)), [Published("destino")]);

        Assert.Equal(["destino"], links.Outgoing);
        Assert.Empty(links.Broken);
    }

    [Fact]
    public void Un_enlace_a_localhost_lleva_al_articulo_y_queda_anotado_como_local()
    {
        const string href = "http://localhost:5034/articulos/destino";

        var links = LinksOf(Published("origen", Link(href)), [Published("destino")]);

        Assert.Equal(["destino"], links.Outgoing);
        Assert.Empty(links.Broken);
        Assert.Equal([href], links.Local);
    }

    [Fact]
    public void Anota_las_fuentes_que_llevan_a_la_portada_de_un_dominio()
    {
        var html = Link("https://www.idae.es/") + Link("https://cnmc.es") + Link("https://www.boe.es/buscar/act.php?id=BOE-A-2019-5089")
            + Link("https://www.idae.es/?q=ayudas") + Link("https://unautonomo.com/") + Link("/");

        var links = LinksOf(Published("origen", html), []);

        Assert.Equal(["https://www.idae.es/", "https://cnmc.es"], links.SourceRoots);
    }

    [Fact]
    public void Un_enlace_absoluto_de_otro_dominio_no_es_interno()
    {
        var links = LinksOf(Published("origen", Link("https://otro.example/articulos/destino")), [Published("destino")]);

        Assert.Empty(links.Outgoing);
        Assert.Empty(links.Broken);
    }

    [Fact]
    public void Sin_la_direccion_del_sitio_solo_cuentan_los_enlaces_relativos()
    {
        var origen = Published("origen", Link("/articulos/destino") + Link("https://unautonomo.com/articulos/destino"));

        var links = new InternalLinkGraph([origen, Published("destino")], [], baseUri: null).Of(origen);

        Assert.Equal(["destino"], links.Outgoing);
        Assert.Empty(links.Broken);
    }

    [Fact]
    public void Los_enlaces_a_otras_paginas_internas_no_cuentan()
    {
        var html = Link("/categoria/solar") + Link("#seccion") + Link("mailto:hola@unautonomo.com") + Link("/articulos");

        var links = LinksOf(Published("origen", html), []);

        Assert.Empty(links.Outgoing);
        Assert.Empty(links.Broken);
    }

    [Fact]
    public void Un_enlace_a_un_articulo_que_no_existe_esta_roto_y_se_cuenta_una_vez()
    {
        var links = LinksOf(Published("origen", Link("/articulos/borrado") + Link("/articulos/borrado")), []);

        Assert.Equal(["/articulos/borrado"], links.Broken);
        Assert.Empty(links.Outgoing);
    }

    [Fact]
    public void Un_enlace_a_un_borrador_esta_roto_porque_no_se_ve_en_publico()
    {
        var graph = new InternalLinkGraph([Published("origen", Link("/articulos/borrador"))], [], Site);

        Assert.Equal(["/articulos/borrador"], graph.Of(Published("origen", Link("/articulos/borrador"))).Broken);
    }

    [Fact]
    public void Un_enlace_a_una_direccion_antigua_con_redireccion_no_esta_roto_y_cuenta_para_el_nuevo()
    {
        var destino = Published("nuevo");
        var origen = Published("origen", Link("/articulos/viejo"));
        var graph = new InternalLinkGraph([origen, destino], [Redirect("/articulos/viejo", "/articulos/nuevo")], Site);

        Assert.Equal(["nuevo"], graph.Of(origen).Outgoing);
        Assert.Empty(graph.Of(origen).Broken);
        Assert.Equal(1, graph.Of(destino).Incoming);
    }

    [Fact]
    public void Una_redireccion_a_un_articulo_que_ya_no_existe_deja_el_enlace_roto()
    {
        var origen = Published("origen", Link("/articulos/viejo"));

        var links = new InternalLinkGraph([origen], [Redirect("/articulos/viejo", "/articulos/borrado")], Site).Of(origen);

        Assert.Equal(["/articulos/viejo"], links.Broken);
    }

    [Fact]
    public void Una_redireccion_a_otro_tipo_de_pagina_no_es_un_enlace_roto()
    {
        var origen = Published("origen", Link("/articulos/viejo"));

        var links = new InternalLinkGraph([origen], [Redirect("/articulos/viejo", "/categoria/solar")], Site).Of(origen);

        Assert.Empty(links.Broken);
        Assert.Empty(links.Outgoing);
    }

    [Fact]
    public void El_propio_articulo_no_cuenta_como_enlace_ni_como_enlazado()
    {
        var origen = Published("origen", Link("/articulos/origen"));

        var links = new InternalLinkGraph([origen], [], Site).Of(origen);

        Assert.Empty(links.Outgoing);
        Assert.Empty(links.Broken);
        Assert.Equal(0, links.Incoming);
    }

    [Fact]
    public void Cuenta_los_articulos_que_enlazan_a_uno_sin_repetir()
    {
        var destino = Published("destino");
        var a = Published("a", Link("/articulos/destino") + Link("/articulos/destino"));
        var b = Published("b", Link("/articulos/destino"));
        var c = Published("c");

        var graph = new InternalLinkGraph([destino, a, b, c], [], Site);

        Assert.Equal(2, graph.Of(destino).Incoming);
        Assert.Equal(0, graph.Of(c).Incoming);
    }

    [Fact]
    public void De_un_articulo_sin_publicar_no_se_sabe_quien_lo_enlaza()
    {
        var borrador = Draft("borrador", Link("/articulos/destino"));

        var links = new InternalLinkGraph([Published("destino")], [], Site).Of(borrador);

        Assert.Null(links.Incoming);
        Assert.Equal(["destino"], links.Outgoing);
    }

    [Fact]
    public void Un_texto_sin_guardar_se_analiza_con_los_enlaces_que_tiene_en_pantalla()
    {
        var guardado = Published("origen", Link("/articulos/antiguo"));
        var graph = new InternalLinkGraph([guardado, Published("antiguo"), Published("nuevo")], [], Site);

        var links = graph.Of([new ContentParagraphBlockDto { Text = Link("/articulos/nuevo") }], guardado.Id, guardado.Slug);

        Assert.Equal(["nuevo"], links.Outgoing);
        Assert.Equal(0, links.Incoming);
    }

    [Fact]
    public void Un_articulo_nuevo_no_tiene_enlaces_entrantes_conocidos()
    {
        var links = new InternalLinkGraph([Published("a")], [], Site)
            .Of([new ContentParagraphBlockDto { Text = Link("/articulos/a") }], null, null);

        Assert.Equal(["a"], links.Outgoing);
        Assert.Null(links.Incoming);
    }

    [Theory]
    [InlineData("/articulos/Destino")]
    [InlineData("/Articulos/Destino")]
    [InlineData("http://unautonomo.com/articulos/borrado")]
    [InlineData("articulos/destino")]
    [InlineData("/articulos/destino/otra")]
    [InlineData("categoria/solar")]
    public void Un_enlace_que_en_publico_da_404_esta_roto(string href)
    {
        var links = LinksOf(Published("origen", Link(href)), [Published("destino")]);

        Assert.Equal([href], links.Broken);
        Assert.Empty(links.Outgoing);
    }

    [Fact]
    public void Un_enlace_con_mayusculas_no_cuenta_como_enlace_entrante()
    {
        var destino = Published("destino");

        var graph = new InternalLinkGraph([Published("origen", Link("/articulos/Destino")), destino], [], Site);

        Assert.Equal(0, graph.Of(destino).Incoming);
    }

    [Theory]
    [InlineData("/articulos/mi-guia#precio")]
    [InlineData("https://unautonomo.com/articulos/mi-guia")]
    [InlineData("?pagina=2")]
    public void El_enlace_de_un_articulo_a_si_mismo_no_esta_roto_aunque_no_este_publicado(string href)
    {
        var graph = new InternalLinkGraph([Published("destino")], [], Site);
        var blocks = new List<ContentBlockDto> { new ContentParagraphBlockDto { Text = Link(href) } };

        var links = graph.Of(blocks, "id-mi-guia", "mi-guia");

        Assert.Empty(links.Broken);
        Assert.Empty(links.Outgoing);
    }

    [Fact]
    public void Un_enlace_bajo_la_direccion_del_propio_articulo_tambien_da_404()
    {
        var links = LinksOf(Published("origen", Link("/articulos/origen/otra")), []);

        Assert.Equal(["/articulos/origen/otra"], links.Broken);
    }

    [Theory]
    [InlineData("/articulos/2023/viejo", "/articulos/2023/viejo")]
    [InlineData("/Articulos/2023/Viejo/#precio", "/articulos/2023/viejo")]
    [InlineData("/articulos/instalación", "/articulos/instalación")]
    public void Una_redireccion_vale_aunque_la_direccion_antigua_no_tenga_la_forma_de_las_de_ahora(string href, string from)
    {
        var origen = Published("origen", Link(href));

        var links = new InternalLinkGraph([origen, Published("nuevo")], [Redirect(from, "/articulos/nuevo")], Site).Of(origen);

        Assert.Equal(["nuevo"], links.Outgoing);
        Assert.Empty(links.Broken);
    }

    [Fact]
    public void Un_enlace_a_la_direccion_nueva_de_un_articulo_publicado_con_el_slug_cambiado_no_esta_roto()
    {
        var origen = Published("origen");
        var graph = new InternalLinkGraph([origen], [], Site);

        var links = graph.Of([new ContentParagraphBlockDto { Text = Link("/articulos/nuevo#precio") }], origen.Id, "nuevo");

        Assert.Empty(links.Broken);
    }

    [Fact]
    public void Un_articulo_nuevo_con_un_enlace_relativo_sin_barra_a_otro_articulo_lo_cuenta()
    {
        var graph = new InternalLinkGraph([Published("destino")], [], Site);

        var links = graph.Of([new ContentParagraphBlockDto { Text = Link("destino") }], null, null);

        Assert.Equal(["destino"], links.Outgoing);
    }
}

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
    [InlineData("/Articulos/Destino")]
    [InlineData("https://UNAUTONOMO.com/articulos/destino")]
    public void Reconoce_un_enlace_al_articulo_escrito_de_cualquier_forma(string href)
    {
        var links = LinksOf(Published("origen", Link(href)), [Published("destino")]);

        Assert.Equal(["destino"], links.Outgoing);
        Assert.Empty(links.Broken);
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
}

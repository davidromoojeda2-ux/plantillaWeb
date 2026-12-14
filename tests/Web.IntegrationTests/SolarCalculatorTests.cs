using System.Net;
using AngleSharp.Html.Dom;
using AngleSharp.Html.Parser;
using Web.IntegrationTests.Infraestructura;

namespace Web.IntegrationTests;

/// <summary>Página pública de la calculadora solar: cuándo existe y qué enseña (cambio calculadora-solar-pagina).</summary>
[Collection(SiteCollection.Name)]
public sealed class SolarCalculatorTests(SiteFactory factory)
{
    private const string Ruta = "/calculadora-solar";
    private const string Categoria = "/categoria/" + TestData.CategoriaSlug;
    private const string Articulo = "/articulos/" + TestData.ArticuloSlug;

    private static async Task<IHtmlDocument> Abrir(HttpClient client, string ruta = Ruta) =>
        await new HtmlParser().ParseDocumentAsync(await client.GetStringAsync(ruta));

    [Fact]
    public async Task Apagada_no_existe_ni_se_enlaza()
    {
        using var client = factory.CreatePublicClient();

        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(Ruta)).StatusCode);
        foreach (var ruta in new[] { "/", Categoria, Articulo, "/publicaciones", "/sitemaps/paginas.xml" })
            Assert.DoesNotContain(Ruta, await client.GetStringAsync(ruta));
    }

    [Theory]
    [InlineData("/")]
    [InlineData(Categoria)]
    public async Task Disponible_se_ofrece_junto_a_los_mas_leidos(string ruta)
    {
        using var client = factory.WithSolarCalculator().CreatePublic();

        var panel = (await Abrir(client, ruta)).QuerySelector(".most-read + .calc-promo");

        Assert.NotNull(panel);
        Assert.Equal("¿Te compensa una batería?", panel.QuerySelector("h2")!.TextContent);
        Assert.Equal(Ruta, panel.QuerySelector("a")!.GetAttribute("href"));
        // La calculadora usa una batería fija: no recomienda capacidad.
        Assert.DoesNotContain("Capacidad", panel.TextContent);
    }

    [Fact]
    public async Task Disponible_se_ofrece_en_los_articulos_al_lado_y_al_final_del_texto()
    {
        using var client = factory.WithSolarCalculator().CreatePublic();
        var pagina = await Abrir(client, Articulo);

        Assert.Equal(Ruta, pagina.QuerySelector(".article-layout__side .calc-card")?.GetAttribute("href"));
        Assert.Equal(Ruta, pagina.QuerySelector(".article-layout__main .calc-card")?.GetAttribute("href"));
        Assert.NotNull(pagina.QuerySelector(".article-layout__side #tableOfContents"));
    }

    [Theory]
    [InlineData("/")]
    [InlineData(Articulo)]
    [InlineData("/contacto")]
    [InlineData(Ruta)]
    public async Task Disponible_la_enlaza_el_menu_y_no_el_pie(string ruta)
    {
        using var client = factory.WithSolarCalculator().CreatePublic();

        var pagina = await Abrir(client, ruta);

        // El pie no repite el menú (cambio filtros-listados-y-pie, 12 de diciembre de 2026).
        Assert.NotNull(pagina.QuerySelector($"#site-nav-menu a[href='{Ruta}']"));
        Assert.Null(pagina.QuerySelector($".site-footer a[href='{Ruta}']"));
    }

    [Fact]
    public async Task Encendida_sin_firma_responde_404()
    {
        using var client = factory.WithSolarCalculator(signed: false).CreatePublic();
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(Ruta)).StatusCode);
    }

    [Fact]
    public async Task La_vista_previa_avisa_y_no_se_indexa()
    {
        using var client = factory.WithSolarCalculator(signed: false, ("SolarCalculator:RequireReview", "false")).CreatePublic();
        var pagina = await Abrir(client);

        Assert.Contains("noindex", pagina.QuerySelector("meta[name=robots]")!.GetAttribute("content"));
        Assert.Contains("Cifras sin revisar", pagina.QuerySelector(".calc-preview")!.TextContent);
        Assert.DoesNotContain(Ruta, await client.GetStringAsync("/sitemaps/paginas.xml"));
    }

    [Fact]
    public async Task Disponible_se_enlaza_y_lleva_los_datos_para_buscadores()
    {
        using var client = factory.WithSolarCalculator().CreatePublic();
        var pagina = await Abrir(client);

        Assert.Equal(SiteFactory.BaseUrl + Ruta, pagina.QuerySelector("link[rel=canonical]")!.GetAttribute("href"));
        Assert.DoesNotContain("noindex", pagina.QuerySelector("meta[name=robots]")?.GetAttribute("content") ?? "");
        Assert.Null(pagina.QuerySelector(".calc-preview"));
        Assert.Contains("Persona de prueba", pagina.QuerySelector(".calc-review")!.TextContent);
        Assert.Contains("10 de marzo de 2025", pagina.QuerySelector(".calc-review")!.TextContent);
        var datos = string.Concat(pagina.QuerySelectorAll("script[type='application/ld+json']").Select(s => s.TextContent));
        Assert.Contains("\"WebPage\"", datos);
        Assert.Contains("\"BreadcrumbList\"", datos);

        Assert.NotNull((await Abrir(client, "/")).QuerySelector($"#site-nav-menu a[href='{Ruta}']"));
        var sitemap = await client.GetStringAsync("/sitemaps/paginas.xml");
        Assert.Contains(Ruta, sitemap);
        Assert.Contains("2025-03-10", sitemap);
    }

    [Fact]
    public async Task Sin_JavaScript_se_leen_el_metodo_los_supuestos_y_un_ejemplo()
    {
        using var client = factory.WithSolarCalculator().CreatePublic();
        var pagina = await Abrir(client);

        Assert.Equal(4, pagina.QuerySelectorAll(".calc-method > li").Length);
        Assert.Contains("0,20", pagina.QuerySelector(".calc-assumptions")!.TextContent);
        Assert.Contains("De 7,5 a 16", pagina.QuerySelector(".calc-example")!.TextContent);
        Assert.Contains("no un presupuesto", pagina.QuerySelector(".calc-example")!.TextContent);
        Assert.Contains("PVGIS", pagina.QuerySelector(".calc-assumptions")!.TextContent);
        Assert.NotNull(pagina.QuerySelector("noscript"));
    }

    [Fact]
    public async Task El_formulario_ofrece_52_provincias_y_cinco_pasos_con_el_primero_visible()
    {
        using var client = factory.WithSolarCalculator().CreatePublic();
        var pagina = await Abrir(client);

        var provincias = pagina.QuerySelectorAll("select[name=locationId] option[data-latitude]");
        Assert.Equal(52, provincias.Length);
        Assert.Matches(@"^-?\d+\.\d+$", provincias[0].GetAttribute("data-latitude")!);

        var pasos = pagina.QuerySelectorAll("[data-panel]");
        Assert.Equal(5, pasos.Length);
        Assert.Equal([false, true, true, true, true], pasos.Select(p => p.HasAttribute("hidden")));
        Assert.Contains("norte", pagina.QuerySelector("[data-field=orientation]")!.TextContent);
        // El navegador no envía el formulario por su cuenta: las respuestas no llegan nunca a la URL.
        Assert.Equal("dialog", pagina.QuerySelector("form.calc-form")!.GetAttribute("method"));
    }

    [Fact]
    public async Task Cada_dato_del_contrato_tiene_su_campo_y_su_sitio_para_el_error()
    {
        using var client = factory.WithSolarCalculator().CreatePublic();
        var pagina = await Abrir(client);

        foreach (var propiedad in typeof(paginaWeb.Models.Calculadora.SolarEstimateInput).GetProperties())
        {
            var campo = System.Text.Json.JsonNamingPolicy.CamelCase.ConvertName(propiedad.Name);
            Assert.True(pagina.QuerySelector($"[data-field={campo}] [name={campo}]") is not null, $"Falta el campo {campo}.");
            Assert.True(pagina.QuerySelector($"[data-field={campo}] #error-{campo}") is not null, $"Falta el error de {campo}.");
        }
    }

    [Fact]
    public async Task Solo_la_calculadora_carga_su_script()
    {
        using var client = factory.WithSolarCalculator().CreatePublic();

        Assert.Equal("module", (await Abrir(client)).QuerySelector("script[src*='js/dist/calculadora/main.js']")!.GetAttribute("type"));
        // Todas las páginas cargan js/dist/consentimiento (cambio consentimiento-solo-google); la calculadora, solo la suya.
        Assert.Null((await Abrir(client, "/")).QuerySelector("script[src*='js/dist/calculadora']"));
    }

    [Fact]
    public async Task Los_articulos_relacionados_solo_aparecen_si_se_elige_una_categoria()
    {
        using var con = factory.WithSolarCalculator(("SolarCalculator:RelatedCategorySlug", TestData.CategoriaSlug)).CreatePublic();
        using var sin = factory.WithSolarCalculator().CreatePublic();

        Assert.InRange((await Abrir(con)).QuerySelectorAll(".calc-related .post-card").Length, 1, 3);
        Assert.Null((await Abrir(sin)).QuerySelector(".calc-related"));
    }

    [Fact]
    public async Task La_bateria_y_las_ayudas_solo_se_preguntan_cuando_sirven()
    {
        using var client = factory.WithSolarCalculator().WithFixedClock().CreatePublic();
        var pagina = await Abrir(client);

        // El ejemplo arranca sin batería: sus datos no se ven ni se envían hasta que se elija una.
        foreach (var campo in new[] { "batteryCost", "batteryCapacityKwh" })
        {
            var caja = pagina.QuerySelector($"[data-field='{campo}']")!;
            Assert.True(caja.HasAttribute("hidden"));
            Assert.True(caja.QuerySelector("input")!.HasAttribute("disabled"));
        }

        var ayudas = pagina.QuerySelector("[data-field='meetsAidRequirements']")!;
        Assert.Equal("house flat", ayudas.GetAttribute("data-aid-properties"));
        Assert.False(ayudas.HasAttribute("hidden"));
    }

    [Fact]
    public async Task El_HTML_de_la_calculadora_no_cambia_sin_revisarlo()
    {
        using var client = factory.WithSolarCalculator().WithFixedClock().CreatePublic();

        var html = HtmlNormalizer.Normalize(await client.GetStringAsync(Ruta));
        // La versión solo aparece si el script está compilado, y las pruebas no lo necesitan.
        await Verify(html.Replace("calculadora/main.js?v={huella}", "calculadora/main.js"), extension: "html")
            .UseDirectory("Instantaneas")
            .UseFileName("calculadora-solar");
    }
}

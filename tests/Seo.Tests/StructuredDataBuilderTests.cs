using System.Text.Json;
using Application.DTOs;
using paginaWeb.Seo;

namespace Seo.Tests;

public class StructuredDataBuilderTests
{
    private const string BaseUrl = "https://unautonomo.com";

    private static readonly AuthorDto Author = new()
    {
        Name = "Ana Pérez",
        Role = "Ingeniera",
        Bio = "Diseña instalaciones de autoconsumo.",
        PhotoUrl = "/img/autores/ana.webp",
        ProfileUrls = ["https://x.com/anap"],
        PublicPath = "/autores/ana-perez",
        UpdatedAt = new DateTime(2026, 1, 3, 8, 0, 0, DateTimeKind.Utc)
    };

    private static ArticleResponseDto CreateArticle() => new()
    {
        Title = "Cómo instalar placas solares",
        Slug = "como-instalar-placas-solares",
        Summary = "Guía práctica de autoconsumo.",
        Author = "Ana Pérez",
        Tags = ["solar", "autoconsumo", "solar"],
        PublishedAt = new DateTime(2026, 1, 2, 10, 30, 0, DateTimeKind.Utc),
        UpdatedAt = new DateTime(2026, 1, 3, 8, 0, 0, DateTimeKind.Utc),
        ReadingTimeMinutes = 6
    };

    [Fact]
    public void BuildNewsArticle_IncludesRequiredFields()
    {
        var article = CreateArticle();
        var category = new CategoryResponseDto { Name = "Energía", Slug = "energia" };
        var cover = new ImageMetadataResponseDto
        {
            OriginalWidth = 2000,
            OriginalHeight = 1200,
            Variants =
            [
                new ImageVariantDto { Width = 1600, PublicUrl = "https://cdn.example/1600.webp" }
            ]
        };

        var graph = StructuredDataBuilder.BuildNewsArticle(
            article, Author, cover, category, null, BaseUrl, "unautonomo", "/img/logos/logo.svg", 512, 512);

        Assert.Equal("https://schema.org", graph["@context"]);
        Assert.Equal("NewsArticle", graph["@type"]);
        Assert.Equal("Cómo instalar placas solares", graph["headline"]);
        Assert.Equal("2026-01-02T10:30:00+00:00", graph["datePublished"]);
        Assert.Equal("2026-01-03T08:00:00+00:00", graph["dateModified"]);
        Assert.Equal("Energía", graph["articleSection"]);
        Assert.Equal("solar, autoconsumo", graph["keywords"]);
        Assert.Equal("PT6M", graph["timeRequired"]);
        Assert.Equal("https://unautonomo.com/articulos/como-instalar-placas-solares", graph["url"]?.ToString());

        var images = Assert.IsType<Dictionary<string, object?>[]>(graph["image"]);
        var image = Assert.Single(images);
        Assert.Equal("https://cdn.example/1600.webp", image["url"]?.ToString());
        Assert.Equal(1600, Assert.IsType<int>(image["width"]));
        Assert.Equal(960, Assert.IsType<int>(image["height"]));

        var author = Assert.IsType<Dictionary<string, object?>>(graph["author"]);
        Assert.Equal("Person", author["@type"]?.ToString());
        Assert.Equal("Ana Pérez", author["name"]?.ToString());
        Assert.Equal("https://unautonomo.com/autores/ana-perez", author["url"]?.ToString());
        Assert.Equal("Ingeniera", author["jobTitle"]);
        Assert.Equal(["https://x.com/anap"], Assert.IsAssignableFrom<IReadOnlyList<string>>(author["sameAs"]));
        Assert.Equal("https://unautonomo.com/img/autores/ana.webp", author["image"]?.ToString());
    }

    [Fact]
    public void BuildNewsArticle_PrefersLargestVariantOverCoverImageUrl()
    {
        var article = CreateArticle();
        article.CoverImageUrl = "https://cdn.example/800.webp";

        var cover = new ImageMetadataResponseDto
        {
            OriginalWidth = 1920,
            OriginalHeight = 1080,
            Variants =
            [
                new ImageVariantDto { Width = 400, PublicUrl = "https://cdn.example/400.webp" },
                new ImageVariantDto { Width = 800, PublicUrl = "https://cdn.example/800.webp" },
                new ImageVariantDto { Width = 1600, PublicUrl = "https://cdn.example/1600.webp" }
            ]
        };

        var graph = StructuredDataBuilder.BuildNewsArticle(
            article, Author, cover, null, null, BaseUrl, "unautonomo", null, 0, 0);

        var image = Assert.Single(Assert.IsType<Dictionary<string, object?>[]>(graph["image"]));
        Assert.Equal("https://cdn.example/1600.webp", image["url"]?.ToString());
        Assert.Equal(1600, Assert.IsType<int>(image["width"]));
        Assert.Equal(900, Assert.IsType<int>(image["height"]));
    }

    [Fact]
    public void BuildNewsArticle_FallsBackToCoverImageUrl_WhenNoVariants()
    {
        var article = CreateArticle();
        article.CoverImageUrl = "https://media.example/original.jpg";

        var cover = new ImageMetadataResponseDto { OriginalWidth = 2000, OriginalHeight = 1000 };

        var graph = StructuredDataBuilder.BuildNewsArticle(
            article, Author, cover, null, null, BaseUrl, "unautonomo", null, 0, 0);

        var image = Assert.Single(Assert.IsType<Dictionary<string, object?>[]>(graph["image"]));
        Assert.Equal("https://media.example/original.jpg", image["url"]?.ToString());
        Assert.Equal(2000, Assert.IsType<int>(image["width"]));
        Assert.Equal(1000, Assert.IsType<int>(image["height"]));
    }

    [Fact]
    public void BuildNewsArticle_FallsBackToOrganizationAuthor_WhenAuthorIsEmpty()
    {
        var article = CreateArticle();

        var graph = StructuredDataBuilder.BuildNewsArticle(
            article, new AuthorDto(), null, null, null, BaseUrl, "unautonomo", null, 0, 0);

        var author = Assert.IsType<Dictionary<string, object?>>(graph["author"]);
        Assert.Equal("Organization", author["@type"]);
        Assert.Equal("unautonomo", author["name"]);
    }

    // ── Entidades enlazadas (json-ld-entidades-enlazadas) ────────────────────

    private const string OrganizationId = "https://unautonomo.com/#organization";
    private const string WebSiteId = "https://unautonomo.com/#website";

    private static string? IdOf(object? node) =>
        Assert.IsType<Dictionary<string, object?>>(node)["@id"]?.ToString();

    [Theory]
    [InlineData("https://unautonomo.com")]
    [InlineData("https://unautonomo.com/")]
    public void La_organizacion_y_el_sitio_llevan_identificadores_estables(string baseUrl)
    {
        var organization = StructuredDataBuilder.BuildOrganization(baseUrl, "unautonomo", "/img/logos/logo.png", 512, 512);
        var webSite = StructuredDataBuilder.BuildWebSite(baseUrl, "unautonomo");

        Assert.Equal(OrganizationId, organization["@id"]);
        Assert.Equal(WebSiteId, webSite["@id"]);
        Assert.Equal(OrganizationId, IdOf(webSite["publisher"]));
    }

    [Fact]
    public void El_editor_del_articulo_lleva_el_id_de_la_organizacion_y_sus_datos()
    {
        var graph = StructuredDataBuilder.BuildNewsArticle(
            CreateArticle(), Author, null, null, null, BaseUrl, "unautonomo", "/img/logos/logo.png", 512, 512);

        var publisher = Assert.IsType<Dictionary<string, object?>>(graph["publisher"]);
        Assert.Equal(OrganizationId, publisher["@id"]);
        Assert.Equal("unautonomo", publisher["name"]);
        Assert.Equal(BaseUrl, publisher["url"]);
        Assert.NotNull(publisher["logo"]);
    }

    [Fact]
    public void Un_articulo_sin_autor_con_nombre_lo_firma_la_organizacion_con_su_id()
    {
        var graph = StructuredDataBuilder.BuildNewsArticle(
            CreateArticle(), new AuthorDto(), null, null, null, BaseUrl, "unautonomo", null, 0, 0);

        Assert.Equal(OrganizationId, IdOf(graph["author"]));
    }

    [Fact]
    public void El_mismo_autor_tiene_el_mismo_id_en_el_articulo_y_en_su_perfil()
    {
        var article = StructuredDataBuilder.BuildNewsArticle(
            CreateArticle(), Author, null, null, null, BaseUrl, "unautonomo", null, 0, 0);
        var profile = StructuredDataBuilder.BuildProfilePage(Author, "unautonomo", BaseUrl);

        const string expected = "https://unautonomo.com/autores/ana-perez#autor";
        Assert.Equal(expected, IdOf(article["author"]));
        Assert.Equal(expected, IdOf(profile["mainEntity"]));
    }

    [Fact]
    public void Un_autor_sin_pagina_publica_no_lleva_id()
    {
        var withoutPage = new AuthorDto { Name = "Luis Gil" };

        var graph = StructuredDataBuilder.BuildNewsArticle(
            CreateArticle(), withoutPage, null, null, null, BaseUrl, "unautonomo", null, 0, 0);

        var author = Assert.IsType<Dictionary<string, object?>>(graph["author"]);
        Assert.False(author.ContainsKey("@id"));
        Assert.Equal("Luis Gil", author["name"]);
    }

    public static TheoryData<string, Dictionary<string, object?>> PaginasDelSitio => new()
    {
        { "NewsArticle", StructuredDataBuilder.BuildNewsArticle(CreateArticle(), Author, null, null, null, BaseUrl, "unautonomo", null, 0, 0) },
        { "ProfilePage", StructuredDataBuilder.BuildProfilePage(Author, "unautonomo", BaseUrl) },
        { "CollectionPage", StructuredDataBuilder.BuildCollectionPage("Energía", null, "/categoria/energia", [], BaseUrl) },
        { "WebPage", StructuredDataBuilder.BuildWebPage("Calculadora", null, "/calculadora-solar", null, BaseUrl) },
        { "ContactPage", StructuredDataBuilder.BuildWebPage("Contacto", null, "/contacto", null, BaseUrl, "ContactPage") }
    };

    [Theory]
    [MemberData(nameof(PaginasDelSitio))]
    public void Cada_pagina_declara_que_pertenece_al_sitio(string type, Dictionary<string, object?> graph)
    {
        Assert.Equal(type, graph["@type"]);
        Assert.Equal(WebSiteId, IdOf(graph["isPartOf"]));
    }

    [Fact]
    public void La_pagina_de_autor_declara_ProfilePage_con_la_persona()
    {
        var graph = StructuredDataBuilder.BuildProfilePage(Author, "unautonomo", BaseUrl);

        Assert.Equal("ProfilePage", graph["@type"]);
        var person = Assert.IsType<Dictionary<string, object?>>(graph["mainEntity"]);
        Assert.Equal("Person", person["@type"]);
        Assert.Equal(Author.Bio, person["description"]);
    }

    [Fact]
    public void Un_equipo_se_declara_como_Organization_sin_cargo()
    {
        var graph = StructuredDataBuilder.BuildProfilePage(
            Author with { Kind = Domain.Entities.AuthorKind.Equipo }, "unautonomo", BaseUrl);

        var team = Assert.IsType<Dictionary<string, object?>>(graph["mainEntity"]);
        Assert.Equal("Organization", team["@type"]);
        Assert.False(team.ContainsKey("jobTitle"));
    }

    [Fact]
    public void BuildBreadcrumbList_NumbersItemsAndBuildsAbsoluteUrls()
    {
        var graph = StructuredDataBuilder.BuildBreadcrumbList(
            [
                new BreadcrumbItem("Inicio", "/"),
                new BreadcrumbItem("Energía", "/categoria/energia"),
                new BreadcrumbItem("Artículo")
            ],
            BaseUrl);

        Assert.Equal("BreadcrumbList", graph["@type"]?.ToString());
        var elements = Assert.IsType<List<Dictionary<string, object?>>>(graph["itemListElement"]);
        Assert.Equal(3, elements.Count);
        Assert.Equal(1, Assert.IsType<int>(elements[0]["position"]));
        Assert.Equal("https://unautonomo.com/", elements[0]["item"]?.ToString());
        Assert.Equal(2, Assert.IsType<int>(elements[1]["position"]));
        Assert.Equal("https://unautonomo.com/categoria/energia", elements[1]["item"]?.ToString());
        Assert.False(elements[2].ContainsKey("item"));
    }

    [Fact]
    public void BuildWebSite_AddsSearchAction()
    {
        var graph = StructuredDataBuilder.BuildWebSite(BaseUrl, "unautonomo");

        Assert.Equal("WebSite", graph["@type"]?.ToString());
        var action = Assert.IsType<Dictionary<string, object?>>(graph["potentialAction"]);
        Assert.Equal("SearchAction", action["@type"]?.ToString());
        var target = Assert.IsType<Dictionary<string, object?>>(action["target"]);
        Assert.Equal(
            "https://unautonomo.com/publicaciones?q={search_term_string}",
            target["urlTemplate"]?.ToString());
        Assert.Equal("required name=search_term_string", action["query-input"]?.ToString());
    }

    [Fact]
    public void BuildOrganization_IncludesLogoAndSocialProfiles()
    {
        var graph = StructuredDataBuilder.BuildOrganization(
            BaseUrl,
            "unautonomo",
            "/img/logos/logo.svg",
            512,
            512,
            ["https://x.com/unautonomo", "https://x.com/unautonomo", ""]);

        var logo = Assert.IsType<Dictionary<string, object?>>(graph["logo"]);
        Assert.Equal("https://unautonomo.com/img/logos/logo.svg", logo["url"]?.ToString());
        Assert.Equal(512, Assert.IsType<int>(logo["width"]));

        var sameAs = Assert.IsType<List<string>>(graph["sameAs"]);
        Assert.Equal(new[] { "https://x.com/unautonomo" }, sameAs);
    }

    [Fact]
    public void BuildCollectionPage_BuildsItemList()
    {
        var graph = StructuredDataBuilder.BuildCollectionPage(
            "Energía",
            "Noticias de energía solar.",
            "/categoria/energia?page=2",
            [
                new ArticleListItem("Artículo A", "/articulos/a"),
                new ArticleListItem("Artículo B", "/articulos/b")
            ],
            BaseUrl);

        Assert.Equal("CollectionPage", graph["@type"]?.ToString());
        Assert.Equal("https://unautonomo.com/categoria/energia?page=2", graph["url"]?.ToString());

        var itemList = Assert.IsType<Dictionary<string, object?>>(graph["mainEntity"]);
        Assert.Equal("ItemList", itemList["@type"]?.ToString());
        Assert.Equal(2, Assert.IsType<int>(itemList["numberOfItems"]));

        var elements = Assert.IsType<List<Dictionary<string, object?>>>(itemList["itemListElement"]);
        Assert.Equal("https://unautonomo.com/articulos/a", elements[0]["url"]?.ToString());
        Assert.Equal(2, Assert.IsType<int>(elements[1]["position"]));
    }

    [Fact]
    public void BuildWebPage_IncludesDateModified()
    {
        var graph = StructuredDataBuilder.BuildWebPage(
            "Política de privacidad",
            "Cómo tratamos tus datos.",
            "/info/politica-de-privacidad",
            new DateTime(2026, 2, 1, 9, 0, 0, DateTimeKind.Utc),
            BaseUrl);

        Assert.Equal("WebPage", graph["@type"]?.ToString());
        Assert.Equal("2026-02-01T09:00:00+00:00", graph["dateModified"]?.ToString());
    }

    [Fact]
    public void Render_ProducesValidJsonWrappedInScriptTag()
    {
        var graph = StructuredDataBuilder.BuildWebSite(BaseUrl, "unautonomo");
        var html = JsonLd.Render(graph).Value ?? string.Empty;

        Assert.StartsWith("<script type=\"application/ld+json\">", html);
        Assert.EndsWith("</script>", html);

        var json = html[(html.IndexOf('>') + 1)..^"</script>".Length];
        using var document = JsonDocument.Parse(json);
        Assert.Equal("https://schema.org", document.RootElement.GetProperty("@context").GetString());
    }

    [Fact]
    public void Render_EscapesClosingScriptTags()
    {
        var html = JsonLd.Render(new { note = "</script><script>alert(1)</script>" }).Value ?? string.Empty;

        Assert.Contains("<\\/script>", html);
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(html, "</script>"));
    }
}

using System.Runtime.CompilerServices;
using AngleSharp.Html.Dom;
using AngleSharp.Html.Parser;
using Application.Common;
using Application.DTOs.ContentBlocks;
using Application.Realtime;
using Application.Seo;
using Application.Users;
using SeoScreen = paginaWeb.Components.Admin.SeoOverview;
using Domain.ContentBlocks;
using Domain.Entities;
using Domain.ValueObjects;
using Infrastructure.Persistence;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using MongoDB.Driver;
using paginaWeb.Components.Admin;
using paginaWeb.Models;
using paginaWeb.Security;
using Web.IntegrationTests.Infraestructura;

namespace Web.IntegrationTests.Admin;

/// <summary>Las pantallas de SEO del panel (cambio <c>fase-7-panel-seo</c>), pintadas con los servicios reales y el permiso de cada rol.</summary>
[Collection(SiteCollection.Name)]
public class SeoScreensTests(SiteFactory factory)
{
    private const string GenericError = "No se pudo completar la acción";

    private MongoDbContext Db => factory.Services.GetRequiredService<MongoDbContext>();

    private async Task<IHtmlDocument> RenderAsync<TScreen>(AdminRole role, Dictionary<string, object?>? parameters = null)
        where TScreen : IComponent
    {
        using var scope = factory.Services.CreateScope();
        var session = new AdminSession("b00000000000000000000001", "ana", "Ana", role, "sello", false);
        scope.ServiceProvider.GetRequiredService<IHttpContextAccessor>().HttpContext =
            new DefaultHttpContext { User = session.ToPrincipal() };
        ((IHostEnvironmentNavigationManager)scope.ServiceProvider.GetRequiredService<NavigationManager>())
            .Initialize($"{SiteFactory.BaseUrl}/", $"{SiteFactory.BaseUrl}/admin");

        await using var renderer = new HtmlRenderer(scope.ServiceProvider, scope.ServiceProvider.GetRequiredService<ILoggerFactory>());
        var html = await renderer.Dispatcher.InvokeAsync(async () =>
            (await renderer.RenderComponentAsync<TScreen>(ParameterView.FromDictionary(parameters ?? []))).ToHtmlString());

        Assert.DoesNotContain(GenericError, html);
        return new HtmlParser().ParseDocument(html);
    }

    private static Article Published(string tag, string name, string summary = "", string? categoryId = null, string body = "Texto")
    {
        var article = new Article
        {
            Slug = $"{name}-{tag}",
            Title = $"{name} {tag}",
            Summary = summary,
            CategoryId = categoryId,
            Blocks = [new ContentParagraphBlock { Text = RichText.Create(body, body) }]
        };
        article.Publicar(DateTime.UtcNow);
        return article;
    }

    /// <summary>Guarda los artículos, ejecuta la prueba y los borra.</summary>
    private async Task WithArticlesAsync(IReadOnlyList<Article> articles, Func<Task> test)
    {
        await Db.Articles.InsertManyAsync(articles);
        try
        {
            await test();
        }
        finally
        {
            var ids = articles.Select(a => a.Id).ToList();
            await Db.Articles.DeleteManyAsync(a => ids.Contains(a.Id));
        }
    }

    private static string NewTag() => Guid.NewGuid().ToString("N")[..8];

    private static Dictionary<string, object?> Filter(string? tipo = null, string? q = null, int pagina = 1) => new()
    {
        [nameof(SeoScreen.Tipo)] = tipo, [nameof(SeoScreen.Q)] = q, [nameof(SeoScreen.Pagina)] = pagina
    };

    [Fact]
    public async Task La_pantalla_enseña_a_administradores_y_editores_los_avisos_de_cada_articulo()
    {
        var tag = NewTag();
        var short1 = Published(tag, "Corto");
        var broken = Published(tag, "Roto", body: "<a href=\"/articulos/no-existe-" + tag + "\">enlace</a>");
        await WithArticlesAsync([short1, broken], async () =>
        {
            foreach (var role in new[] { AdminRole.Administrador, AdminRole.Editor })
            {
                using var page = await RenderAsync<SeoScreen>(role, Filter(q: tag));
                var text = page.Body!.TextContent;

                Assert.Contains("Publicados", text);
                Assert.Contains("Sin enlaces que lleguen", text);
                Assert.Contains($"Corto {tag}", text);
                Assert.Contains("muy corto", text);
                Assert.Contains("Ningún artículo publicado lo enlaza", text);
                Assert.Contains("Enlace interno roto", text);
                Assert.Contains($"no-existe-{tag}", text);

                Assert.NotNull(page.QuerySelector($"a[href='/admin/articulos/editar/{short1.Id}']"));
                var view = page.QuerySelector($"a[href='/articulos/{short1.Slug}']");
                Assert.Equal("_blank", view?.GetAttribute("target"));
                Assert.Equal("noopener", view?.GetAttribute("rel"));
            }
        });
    }

    [Fact]
    public async Task Los_errores_salen_con_su_gravedad_escrita_y_antes_que_los_avisos()
    {
        var tag = NewTag();
        var warning = Published(tag, "Aviso", summary: new string('r', 100), body: "Texto");
        var error = Published(tag, "Error", body: $"<a href=\"/articulos/no-existe-{tag}\">enlace</a>");
        await WithArticlesAsync([warning, error], async () =>
        {
            using var page = await RenderAsync<SeoScreen>(AdminRole.Administrador, Filter(q: tag));

            var titles = page.QuerySelectorAll("a[data-seo-article]").Select(a => a.TextContent.Trim()).ToList();
            Assert.Equal([$"Error {tag}", $"Aviso {tag}"], titles);
            Assert.Contains("Error", page.QuerySelectorAll("span.rounded-md").Select(b => b.TextContent.Trim()));
            Assert.Contains("Aviso", page.QuerySelectorAll("span.rounded-md").Select(b => b.TextContent.Trim()));
        });
    }

    [Fact]
    public async Task Un_autor_no_recibe_la_lista_de_avisos()
    {
        var tag = NewTag();
        await WithArticlesAsync([Published(tag, "Corto")], async () =>
        {
            using var page = await RenderAsync<SeoScreen>(AdminRole.Autor, Filter(q: tag));

            Assert.NotNull(page.QuerySelector("[role=alert]"));
            Assert.DoesNotContain($"Corto {tag}", page.Body!.TextContent);
            Assert.Null(page.QuerySelector("form[role=search]"));
        });
    }

    [Fact]
    public async Task El_filtro_por_tipo_deja_solo_los_artículos_con_ese_aviso()
    {
        var tag = NewTag();
        var stale = Published(tag, "Antiguo");
        stale.UpdatedAt = DateTime.UtcNow.AddMonths(-14);
        var fresh = Published(tag, "Reciente");
        await WithArticlesAsync([stale, fresh], async () =>
        {
            using var page = await RenderAsync<SeoScreen>(AdminRole.Administrador, Filter(SeoRules.Stale, tag));

            Assert.Contains($"Antiguo {tag}", page.Body!.TextContent);
            Assert.DoesNotContain($"Reciente {tag}", page.Body.TextContent);
            Assert.Equal(SeoRules.Stale, page.QuerySelector("select[name=tipo] option[selected]")?.GetAttribute("value"));
            Assert.Equal(tag, page.QuerySelector("input[name=q]")?.GetAttribute("value"));
        });
    }

    [Fact]
    public async Task El_filtro_de_errores_deja_solo_los_artículos_con_algun_error()
    {
        var tag = NewTag();
        var error = Published(tag, "Roto", body: $"<a href=\"/articulos/no-existe-{tag}\">enlace</a>");
        var warning = Published(tag, "Corto", summary: new string('r', 100));
        await WithArticlesAsync([error, warning], async () =>
        {
            using var page = await RenderAsync<SeoScreen>(AdminRole.Administrador, Filter(SeoScreen.ErrorsOnly, tag));

            Assert.Contains($"Roto {tag}", page.Body!.TextContent);
            Assert.DoesNotContain($"Corto {tag}", page.Body.TextContent);
        });
    }

    [Fact]
    public async Task Sin_coincidencias_dice_que_no_hay_resultados_y_ofrece_quitar_los_filtros()
    {
        using var page = await RenderAsync<SeoScreen>(AdminRole.Administrador, Filter(q: $"nada-{NewTag()}"));

        Assert.Contains("Ningún resultado con este filtro", page.Body!.TextContent);
        Assert.NotNull(page.QuerySelector("a[href='/admin/seo']"));
    }

    [Fact]
    public async Task Un_tipo_de_aviso_que_nadie_tiene_se_cuenta_como_todo_en_orden()
    {
        using var page = await RenderAsync<SeoScreen>(AdminRole.Administrador, Filter("no-existe"));

        Assert.Contains("Ningún artículo tiene este aviso", page.Body!.TextContent);
        Assert.DoesNotContain("Ningún resultado con este filtro", page.Body.TextContent);
    }

    [Fact]
    public async Task La_pagina_va_en_la_direccion_y_conserva_los_filtros()
    {
        var tag = NewTag();
        var articles = Enumerable.Range(1, 21).Select(i => Published(tag, $"Artículo{i:00}")).ToList();
        await WithArticlesAsync(articles, async () =>
        {
            using var first = await RenderAsync<SeoScreen>(AdminRole.Administrador, Filter(q: tag));
            using var second = await RenderAsync<SeoScreen>(AdminRole.Administrador, Filter(q: tag, pagina: 2));

            Assert.Equal(20, first.QuerySelectorAll("a[data-seo-article]").Length);
            Assert.Equal($"/admin/seo?q={tag}&pagina=2", first.QuerySelector("nav a[rel=next]")?.GetAttribute("href"));
            Assert.Null(first.QuerySelector("nav a[rel=prev]"));

            Assert.Single(second.QuerySelectorAll("a[data-seo-article]"));
            Assert.Equal($"/admin/seo?q={tag}&pagina=1", second.QuerySelector("nav a[rel=prev]")?.GetAttribute("href"));
        });
    }

    [Fact]
    public async Task La_vista_previa_recorta_un_titulo_largo_y_lo_explica()
    {
        var long1 = "Guía completa para elegir una batería doméstica de litio para tu autoconsumo";
        using var page = await RenderAsync<GooglePreview>(AdminRole.Editor, new()
        {
            [nameof(GooglePreview.Title)] = long1,
            [nameof(GooglePreview.Description)] = new string('d', 100),
            [nameof(GooglePreview.Url)] = "https://unautonomo.com/articulos/guia",
            [nameof(GooglePreview.FallbackDescription)] = SiteBrand.DefaultDescription
        });

        var title = page.QuerySelector("[data-preview-title]")!.TextContent;
        Assert.EndsWith("…", title);
        Assert.StartsWith("Guía completa para elegir", title);
        Assert.Contains("Google cortaría el título", page.Body!.TextContent);
        Assert.Contains("unautonomo.com › articulos › guia", page.Body.TextContent);
    }

    [Fact]
    public async Task La_vista_previa_compone_el_titulo_como_la_pagina_y_dice_que_cabe()
    {
        using var page = await RenderAsync<GooglePreview>(AdminRole.Editor, new()
        {
            [nameof(GooglePreview.Title)] = "Cuánto cuesta el autoconsumo",
            [nameof(GooglePreview.Description)] = new string('d', 100),
            [nameof(GooglePreview.FallbackDescription)] = SiteBrand.DefaultDescription
        });

        Assert.Equal($"Cuánto cuesta el autoconsumo - {SiteBrand.Name}", page.QuerySelector("[data-preview-title]")!.TextContent);
        Assert.Contains("caben enteros", page.Body!.TextContent);
    }

    [Fact]
    public async Task Sin_resumen_la_vista_previa_enseña_la_descripcion_generica_y_avisa()
    {
        using var page = await RenderAsync<GooglePreview>(AdminRole.Editor, new()
        {
            [nameof(GooglePreview.Title)] = "Cuánto cuesta el autoconsumo",
            [nameof(GooglePreview.Description)] = "  ",
            [nameof(GooglePreview.FallbackDescription)] = SiteBrand.DefaultDescription
        });

        Assert.Equal(SiteBrand.DefaultDescription, page.QuerySelector("[data-preview-description]")!.TextContent);
        Assert.Contains("descripción genérica del sitio", page.Body!.TextContent);
    }

    [Fact]
    public async Task Sin_resumen_y_sin_descripcion_generica_la_vista_previa_dice_lo_que_publica_la_pagina()
    {
        using var page = await RenderAsync<GooglePreview>(AdminRole.Editor, new()
        {
            [nameof(GooglePreview.Title)] = "Cuánto cuesta el autoconsumo",
            [nameof(GooglePreview.Description)] = ""
        });

        Assert.Equal("", page.QuerySelector("[data-preview-description]")!.TextContent);
        Assert.Contains("la página saldría sin descripción y Google elegiría un fragmento del texto", page.Body!.TextContent);
        Assert.DoesNotContain("genérica", page.Body.TextContent);
    }

    [Fact]
    public async Task El_panel_de_un_articulo_no_enseña_una_descripcion_que_la_pagina_no_publica()
    {
        using var page = await RenderAsync<ArticleSeoPanel>(AdminRole.Editor, PanelParameters(null, new ArticleSeoDraft("Título", "", "slug", null, null, null)));

        Assert.DoesNotContain(SiteBrand.DefaultDescription, page.Body!.TextContent);
    }

    private static Dictionary<string, object?> PanelParameters(string? articleId, ArticleSeoDraft? draft) => new()
    {
        [nameof(ArticleSeoPanel.ArticleId)] = articleId,
        [nameof(ArticleSeoPanel.Title)] = draft?.Title,
        [nameof(ArticleSeoPanel.Summary)] = draft?.Summary,
        [nameof(ArticleSeoPanel.Slug)] = draft?.Slug,
        [nameof(ArticleSeoPanel.GetDraft)] = (Func<Task<ArticleSeoDraft?>>)(() => Task.FromResult(draft))
    };

    [Fact]
    public async Task El_panel_revisa_al_abrir_un_articulo_que_existe_y_agrupa_los_avisos_por_gravedad()
    {
        var tag = NewTag();
        var article = Published(tag, "Bateria");
        var related = Published(tag, "Batería doméstica litio");
        await WithArticlesAsync([article, related], async () =>
        {
            var draft = new ArticleSeoDraft(
                "Elegir una batería doméstica de litio", "", article.Slug, null, null, null,
                [new ContentParagraphBlockDto { Text = "<p>Texto</p>" }], []);

            using var page = await RenderAsync<ArticleSeoPanel>(AdminRole.Editor, PanelParameters(article.Id, draft));

            Assert.NotNull(page.QuerySelector("[data-seo-review]"));
            var headings = page.QuerySelectorAll("h4").Select(h => h.TextContent.Trim()).ToList();
            Assert.Contains(headings, h => h.StartsWith("Errores ("));
            Assert.Contains(headings, h => h.StartsWith("Avisos ("));
            Assert.Contains("Sin resumen", page.Body!.TextContent.Replace("Sin resumen:", "Sin resumen"));
            Assert.Contains(page.QuerySelectorAll("button"), b => b.TextContent.Trim() == "Ir al campo" && b.GetAttribute("aria-label")!.StartsWith("Ir al campo: "));
            Assert.Equal("Revisar", page.QuerySelectorAll("button").First().TextContent.Trim());

            var suggestion = page.QuerySelectorAll("li").Single(li => li.TextContent.Contains($"Batería doméstica litio {tag}"));
            Assert.Contains("«", suggestion.TextContent);
            Assert.Contains($"/articulos/{related.Slug}", suggestion.TextContent);
            Assert.Equal($"Copiar enlace a Batería doméstica litio {tag}", suggestion.QuerySelector("button")!.GetAttribute("aria-label"));
            Assert.DoesNotContain(page.QuerySelectorAll("li"), li => li.TextContent.Contains($"/articulos/{article.Slug}") && li.QuerySelector("button[aria-label^='Copiar']") is not null);
        });
    }

    [Fact]
    public async Task El_panel_de_un_articulo_nuevo_espera_a_que_se_pulse_revisar()
    {
        var draft = new ArticleSeoDraft("Título nuevo", "", "", null, null, null);

        using var page = await RenderAsync<ArticleSeoPanel>(AdminRole.Autor, PanelParameters(null, draft));

        Assert.Null(page.QuerySelector("[data-seo-review]"));
        Assert.Contains("Pulsa «Revisar»", page.Body!.TextContent);
        Assert.NotNull(page.QuerySelector("[data-preview-title]"));
    }

    [Fact]
    public async Task El_panel_no_revisa_un_articulo_que_la_persona_no_puede_editar()
    {
        var tag = NewTag();
        var article = Published(tag, "Ajeno");
        await WithArticlesAsync([article], async () =>
        {
            var draft = new ArticleSeoDraft("Ajeno", "", article.Slug, null, null, null);

            using var page = await RenderAsync<ArticleSeoPanel>(AdminRole.Autor, PanelParameters(article.Id, draft));

            Assert.Null(page.QuerySelector("[data-seo-review]"));
            Assert.NotNull(page.QuerySelector("[role=alert]"));
        });
    }

    [Fact]
    public async Task El_inicio_enseña_la_salud_del_contenido_solo_a_quien_edita_todos_los_articulos()
    {
        var tag = NewTag();
        await WithArticlesAsync([Published(tag, "Corto")], async () =>
        {
            foreach (var role in new[] { AdminRole.Administrador, AdminRole.Editor })
            {
                using var page = await RenderAsync<DashboardHome>(role);
                Assert.Contains("Salud del contenido", page.Body!.TextContent);
                Assert.NotNull(page.QuerySelector("a[href^='/admin/seo?tipo=']"));
            }

            using var author = await RenderAsync<DashboardHome>(AdminRole.Autor);
            Assert.DoesNotContain("Salud del contenido", author.Body!.TextContent);
            Assert.Null(author.QuerySelector("a[href^='/admin/seo']"));
        });
    }

    [Fact]
    public async Task La_salud_del_inicio_se_recalcula_al_cambiar_un_articulo_y_no_con_un_comentario()
    {
        var loads = 0;
        var changes = new ScriptedChanges(CmsModule.Comments, CmsModule.Articles, CmsModule.Comments, CmsModule.Categories);

        await using var harness = await FormHarness<DashboardSeoHealth>.StartAsync(services => services
            .AddSingleton<ICmsChangeStream>(changes)
            .AddSingleton<IQueryHandler<GetSeoOverviewQuery, Application.Seo.SeoOverview>>(
                new QueryDouble<GetSeoOverviewQuery, Application.Seo.SeoOverview>(_ =>
                {
                    loads++;
                    return new Application.Seo.SeoOverview([], new SeoHealthSummary(0, 0, 0, []));
                })));
        await changes.Handled.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.Equal(2, loads); // Al abrir y con el artículo.
    }

    /// <summary>Emite un cambio de cada módulo; <see cref="Handled"/> termina cuando la pantalla los ha atendido todos.</summary>
    private sealed class ScriptedChanges(params CmsModule[] modules) : ICmsChangeStream
    {
        private readonly TaskCompletionSource _handled = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task Handled => _handled.Task;

        public async IAsyncEnumerable<CmsChangeEvent> SubscribeAsync([EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            foreach (var module in modules)
                yield return new CmsChangeEvent(module, null, CmsChangeOperation.Updated, 1, DateTime.UtcNow);

            _handled.TrySetResult();
            await Task.Delay(Timeout.Infinite, cancellationToken);
        }
    }
}

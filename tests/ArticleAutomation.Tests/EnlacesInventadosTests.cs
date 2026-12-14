using Application.Articles;
using Application.DTOs.Automation;
using Application.DTOs.ContentBlocks;
using Application.Interfaces;
using Domain.ContentBlocks;
using Domain.Entities;
using Domain.ValueObjects;
using Moq;

namespace ArticleAutomation.Tests;

/// <summary>La automatización no deja «En revisión» enlaces internos a artículos que no existen.</summary>
public class EnlacesInventadosTests
{
    private const string Inventado = "/articulos/guia-que-no-existe";

    private static Article Published(string slug)
    {
        var article = new Article
        {
            Id = "id-" + slug,
            Slug = slug,
            Title = slug,
            Summary = "Resumen",
            Blocks = [new ContentParagraphBlock { Text = RichText.Create("Texto", "Texto") }]
        };
        article.Publicar(new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc));
        return article;
    }

    private static GeneratedArticle WithParagraph(string html)
    {
        var article = TestArticles.Valid("Noticia con enlaces");
        article.Blocks.Insert(1, new ContentParagraphBlockDto { Text = html });
        return article;
    }

    private static string SavedHtml(AutomationHarness harness) =>
        string.Join("\n", harness.LastCreated!.Article.Blocks.OfType<ContentParagraphBlockDto>().Select(p => p.Text));

    [Fact]
    public async Task Quita_el_enlace_a_un_articulo_que_no_existe_y_conserva_su_texto_y_los_buenos()
    {
        var harness = new AutomationHarness();
        harness.ArticleRepo.Setup(r => r.GetAllPublishedAsync()).ReturnsAsync([Published("publicado")]);
        harness.Ai.Setup(a => a.GenerateAsync(It.IsAny<TopicGenerationRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => WithParagraph(
                $"Lee <a href=\"{Inventado}\">esta guía</a> y <a href=\"/articulos/publicado\">la otra</a>, " +
                "o usa <a href=\"/calculadora-solar\">la calculadora</a>."));

        var run = await harness.CreateService().RunOnceAsync(AutomationTrigger.Manual, CancellationToken.None);

        var html = SavedHtml(harness);
        Assert.Contains("esta guía", html);
        Assert.DoesNotContain(Inventado, html);
        Assert.Contains("href=\"/articulos/publicado\"", html);
        Assert.Contains("href=\"/calculadora-solar\"", html);
        Assert.Equal([Inventado], Assert.Single(run!.GeneratedArticles).RemovedInternalLinks);
    }

    [Fact]
    public async Task Un_enlace_a_una_direccion_antigua_con_redireccion_se_conserva()
    {
        var harness = new AutomationHarness();
        harness.ArticleRepo.Setup(r => r.GetAllPublishedAsync()).ReturnsAsync([Published("nuevo")]);
        harness.Redirects.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([Redirect.Create("/articulos/antiguo", "/articulos/nuevo", automatic: true, DateTime.UtcNow)]);
        harness.Ai.Setup(a => a.GenerateAsync(It.IsAny<TopicGenerationRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => WithParagraph("Lee <a href=\"/articulos/antiguo\">la guía</a>."));

        var run = await harness.CreateService().RunOnceAsync(AutomationTrigger.Manual, CancellationToken.None);

        Assert.Contains("href=\"/articulos/antiguo\"", SavedHtml(harness));
        Assert.Empty(Assert.Single(run!.GeneratedArticles).RemovedInternalLinks);
    }

    [Fact]
    public async Task Si_se_queda_sin_enlaces_y_el_plan_los_pide_se_reintenta_con_la_correccion()
    {
        var requests = new List<TopicGenerationRequest>();
        var harness = new AutomationHarness().WithSettings(new AutomationSettings
        {
            Enabled = true,
            BaseTopics = ["tecnologia"],
            AutoStandards = false,
            IncludeLinks = true,
            MaxGenerationAttempts = 2
        });
        harness.ArticleRepo.Setup(r => r.GetAllPublishedAsync()).ReturnsAsync([Published("publicado")]);
        harness.Ai.Setup(a => a.GenerateAsync(It.IsAny<TopicGenerationRequest>(), It.IsAny<CancellationToken>()))
            .Callback<TopicGenerationRequest, CancellationToken>((request, _) => requests.Add(request))
            .ReturnsAsync(() => requests.Count == 1
                ? WithParagraph($"Lee <a href=\"{Inventado}\">esta guía</a>.")
                : WithParagraph("Lee <a href=\"/articulos/publicado\">esta guía</a>."));

        var run = await harness.CreateService().RunOnceAsync(AutomationTrigger.Manual, CancellationToken.None);

        Assert.Equal(2, requests.Count);
        Assert.Contains("Faltan enlaces de referencia", requests[1].CorrectionHint);
        Assert.Single(run!.GeneratedArticles);
        Assert.Contains("href=\"/articulos/publicado\"", SavedHtml(harness));
    }
}

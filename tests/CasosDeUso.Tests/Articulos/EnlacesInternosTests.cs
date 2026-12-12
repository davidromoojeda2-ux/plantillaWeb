using Application.Articles;
using Application.DTOs;
using Application.DTOs.Automation;
using Application.DTOs.ContentBlocks;
using Application.Interfaces;
using Application.Serialization;
using Application.Services;
using Domain.Entities;
using Moq;

namespace CasosDeUso.Tests.Articulos;

/// <summary>La corrección con IA y la edición de enlaces solo tocan enlaces externos caídos.</summary>
public class EnlacesInternosTests
{
    private static readonly Uri Base = new("https://unautonomo.com");

    private const string ExternoCaido = "https://caido.example/fuente";
    private const string ExternoSano = "https://sano.example/fuente";
    private const string InternoCaido = "/articulos/viejo";

    private readonly Mock<IArticleLinkChecker> _checker = new();

    public EnlacesInternosTests()
    {
        var caidos = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ExternoCaido, InternoCaido, "https://unautonomo.com/articulos/viejo"
        };
        _checker.Setup(c => c.CheckAsync(It.IsAny<IEnumerable<string>>(), It.IsAny<Uri>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IEnumerable<string> links, Uri _, CancellationToken _) => links
                .Select(url => new ArticleLinkCheckResult(url, caidos.Contains(url) ? 404 : 200, caidos.Contains(url) ? "caido" : "ok", null))
                .ToList());
    }

    private static string Bloques(string html) =>
        ContentBlockJson.Serialize([new ContentParagraphBlockDto { Text = html }]);

    [Fact]
    public async Task La_validacion_senala_los_enlaces_internos()
    {
        var automation = new Mock<IAutomationService>();
        automation.Setup(a => a.GetSettingsAsync(It.IsAny<CancellationToken>())).ReturnsAsync(new AutomationSettings());
        var handler = new ValidateArticleHandler(_checker.Object, automation.Object);

        var result = await handler.HandleAsync(new ValidateArticleQuery(
            "Título", "Resumen", "titulo", "Autor", "cat", null, "Borrador",
            Bloques($"<a href=\"{InternoCaido}\">viejo</a> y <a href=\"{ExternoCaido}\">fuente</a>"), Base));

        Assert.True(result.IsSuccess);
        Assert.Contains(InternoCaido, result.Value.InternalLinkUrls);
        Assert.DoesNotContain(ExternoCaido, result.Value.InternalLinkUrls);
    }

    [Fact]
    public async Task La_correccion_solo_propone_cambios_sobre_externos_caidos()
    {
        var automation = new Mock<IAutomationService>();
        automation.Setup(a => a.GetSettingsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AutomationSettings { AiApiKey = "clave-de-prueba" });

        var articles = new Mock<IArticleService>();
        articles.Setup(a => a.GetInternalLinkCandidatesAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<string?>()))
            .ReturnsAsync([new InternalLinkCandidate { Title = "Existente", Slug = "existente" }]);

        var corrector = new Mock<IAiArticleCorrector>();
        var enviadas = new List<string>();
        corrector.Setup(c => c.CorrectAsync(It.IsAny<ArticleCorrectionRequest>(), It.IsAny<CancellationToken>()))
            .Callback((ArticleCorrectionRequest request, CancellationToken _) => enviadas.AddRange(request.Issues))
            .ReturnsAsync(() => new GeneratedArticle
            {
                Title = "Título",
                Summary = "Resumen",
                Blocks =
                [
                    new ContentParagraphBlockDto
                    {
                        Text = $"<a href=\"{InternoCaido}\">viejo</a>, <a href=\"/articulos/existente\">ok</a>, " +
                               $"<a href=\"/articulos/inventado\">inventado</a>, <a href=\"{ExternoCaido}\">caído</a> " +
                               $"y <a href=\"{ExternoSano}\">sano</a>."
                    }
                ],
                LinkActions =
                [
                    new ArticleLinkAction("remove", InternoCaido, Reason: "interno"),
                    new ArticleLinkAction("remove", ExternoSano, Reason: "sano"),
                    new ArticleLinkAction("remove", ExternoCaido, Reason: "caído")
                ]
            });

        var handler = new CorrectArticleWithAiHandler(automation.Object, articles.Object, corrector.Object, _checker.Object);
        var result = await handler.HandleAsync(new CorrectArticleWithAiCommand(
            "Título",
            "Resumen",
            Bloques($"<a href=\"{InternoCaido}\">viejo</a>, <a href=\"{ExternoCaido}\">caído</a> y <a href=\"{ExternoSano}\">sano</a>."),
            [
                new ArticleCorrectionIssue("link", "Enlace caído externo", ArticleIssueSeverity.Error, ExternoCaido),
                new ArticleCorrectionIssue("link", "Enlace caído interno", ArticleIssueSeverity.Error, InternoCaido),
                new ArticleCorrectionIssue("link", "Enlace restringido", ArticleIssueSeverity.Warning, ExternoSano)
            ],
            Base));

        Assert.True(result.IsSuccess, result.Error?.Message);
        Assert.Contains("Enlace caído externo", enviadas);
        Assert.DoesNotContain("Enlace caído interno", enviadas);
        Assert.DoesNotContain("Enlace restringido", enviadas);

        var accion = Assert.Single(result.Value.LinkActions);
        Assert.Equal("remove", accion.Type);
        Assert.Equal(ExternoCaido, accion.Url, ignoreCase: true);

        Assert.Contains(InternoCaido, result.Value.BlocksJson);
        Assert.Contains("/articulos/existente", result.Value.BlocksJson);
        Assert.DoesNotContain("/articulos/inventado", result.Value.BlocksJson);
        Assert.Contains("inventado", result.Value.BlocksJson);
    }

    [Fact]
    public async Task Corregir_con_IA_un_articulo_existente_no_ofrece_enlazarlo_a_si_mismo()
    {
        var automation = new Mock<IAutomationService>();
        automation.Setup(a => a.GetSettingsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AutomationSettings { AiApiKey = "clave-de-prueba" });
        var articles = new Mock<IArticleService>();
        var corrector = new Mock<IAiArticleCorrector>();
        corrector.Setup(c => c.CorrectAsync(It.IsAny<ArticleCorrectionRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("sin IA en la prueba"));

        var handler = new CorrectArticleWithAiHandler(automation.Object, articles.Object, corrector.Object, _checker.Object);
        await handler.HandleAsync(new CorrectArticleWithAiCommand("Título", "Resumen", Bloques("Texto"), [], Base, "a1"));

        articles.Verify(a => a.GetInternalLinkCandidatesAsync("Título", It.IsAny<int>(), "a1"), Times.Once);
    }

    [Fact]
    public async Task Reescribir_con_IA_no_ofrece_enlazar_el_articulo_original()
    {
        var automation = new Mock<IAutomationService>();
        automation.Setup(a => a.GetSettingsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AutomationSettings { AiApiKey = "clave-de-prueba" });
        var articles = new Mock<IArticleService>();
        articles.Setup(a => a.GetByIdAsync("a1")).ReturnsAsync(new ArticleResponseDto { Id = "a1", Title = "Título" });
        var rewriter = new Mock<IAiArticleRewriter>();
        rewriter.Setup(r => r.RewriteAsync(It.IsAny<ArticleRewriteRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("sin IA en la prueba"));

        var handler = new RewriteArticleWithAiHandler(
            articles.Object, automation.Object, rewriter.Object,
            new Mock<Application.Common.ICommandHandler<CreateArticleCommand, ArticleResponseDto>>().Object,
            FakeActor.System, TimeProvider.System);
        await handler.HandleAsync(new RewriteArticleWithAiCommand("a1"));

        articles.Verify(a => a.GetInternalLinkCandidatesAsync("Título", It.IsAny<int>(), "a1"), Times.Once);
    }

    [Fact]
    public async Task Quitar_enlaces_caidos_conserva_los_internos()
    {
        var handler = new RemoveBrokenLinksHandler(_checker.Object);

        var result = await handler.HandleAsync(new RemoveBrokenLinksCommand(
            Bloques($"<a href=\"{InternoCaido}\">viejo</a> y <a href=\"{ExternoCaido}\">fuente</a>"),
            [InternoCaido, ExternoCaido], Confirmed: true, Base));

        Assert.True(result.IsSuccess);
        Assert.Equal(1, result.Value.Applied);
        Assert.Contains(InternoCaido, result.Value.BlocksJson);
        Assert.DoesNotContain(ExternoCaido, result.Value.BlocksJson);
    }

    [Fact]
    public async Task Aplicar_cambios_ignora_internos_y_enlaces_sanos()
    {
        var handler = new ApplyLinkActionsHandler(_checker.Object);

        var result = await handler.HandleAsync(new ApplyLinkActionsCommand(
            Bloques($"<a href=\"{InternoCaido}\">viejo</a>, <a href=\"{ExternoSano}\">sano</a> y <a href=\"{ExternoCaido}\">fuente</a>"),
            [
                new LinkActionInput("remove", InternoCaido, null),
                new LinkActionInput("remove", ExternoSano, null),
                new LinkActionInput("remove", ExternoCaido, null)
            ],
            Confirmed: true,
            Base));

        Assert.True(result.IsSuccess);
        Assert.Equal(1, result.Value.Applied);
        Assert.Equal(1, result.Value.Skipped);
        Assert.Contains(InternoCaido, result.Value.BlocksJson);
        Assert.Contains(ExternoSano, result.Value.BlocksJson);
        Assert.DoesNotContain(ExternoCaido, result.Value.BlocksJson);
    }
}

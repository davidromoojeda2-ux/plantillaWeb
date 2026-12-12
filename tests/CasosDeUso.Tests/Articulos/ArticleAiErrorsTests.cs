using Application.Articles;
using Application.Common;
using Application.DTOs;
using Application.DTOs.Automation;
using Application.DTOs.ContentBlocks;
using Application.Interfaces;
using Application.Serialization;
using Application.Services;
using CasosDeUso.Tests.Comun;
using Domain.Entities;
using Moq;

namespace CasosDeUso.Tests.Articulos;

/// <summary>Corregir y reescribir con IA avisan con un mensaje claro cuando la IA no está configurada o no responde.</summary>
public class ArticleAiErrorsTests
{
    private static readonly Uri Base = new("https://unautonomo.com");

    private static Mock<IAutomationService> Automation(string? key)
    {
        var automation = new Mock<IAutomationService>();
        automation.Setup(a => a.GetSettingsAsync(It.IsAny<CancellationToken>())).ReturnsAsync(new AutomationSettings { AiApiKey = key });
        return automation;
    }

    private static Mock<IArticleService> Articles()
    {
        var articles = new Mock<IArticleService>();
        articles.Setup(a => a.GetByIdAsync("a1")).ReturnsAsync(new ArticleResponseDto
        {
            Id = "a1", Title = "Baterías", Summary = "Resumen", Status = "Borrador", CreatedById = "b00000000000000000000001",
            Blocks = [new ContentParagraphBlockDto { Text = "Hola" }]
        });
        articles.Setup(a => a.GetInternalLinkCandidatesAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<string?>())).ReturnsAsync([]);
        return articles;
    }

    private static RewriteArticleWithAiHandler Rewrite(Mock<IAutomationService> automation, Mock<IAiArticleRewriter> rewriter) =>
        new(Articles().Object, automation.Object, rewriter.Object, Mock.Of<ICommandHandler<CreateArticleCommand, ArticleResponseDto>>(),
            FakeActor.User(AdminRole.Editor), TimeProvider.System);

    [Fact]
    public async Task Reescribir_sin_clave_de_IA_lo_dice_sin_llamar_a_la_IA()
    {
        var rewriter = new Mock<IAiArticleRewriter>();

        var result = await Rewrite(Automation(null), rewriter).HandleAsync(new RewriteArticleWithAiCommand("a1"));

        Assert.Equal(ErrorType.Validation, result.Error!.Type);
        Assert.Contains("La IA no está configurada", result.Error.Message);
        rewriter.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Reescribir_cuando_la_IA_no_responde_a_tiempo_lo_dice_con_claridad()
    {
        var rewriter = new Mock<IAiArticleRewriter>();
        rewriter.Setup(r => r.RewriteAsync(It.IsAny<ArticleRewriteRequest>(), It.IsAny<CancellationToken>())).ThrowsAsync(new TaskCanceledException());

        var result = await Rewrite(Automation("clave"), rewriter).HandleAsync(new RewriteArticleWithAiCommand("a1"));

        Assert.Equal(ErrorType.Failure, result.Error!.Type);
        Assert.Contains("no respondió a tiempo", result.Error.Message);
    }

    [Fact]
    public async Task Corregir_cuando_la_IA_no_responde_a_tiempo_lo_dice_con_claridad()
    {
        var corrector = new Mock<IAiArticleCorrector>();
        corrector.Setup(c => c.CorrectAsync(It.IsAny<ArticleCorrectionRequest>(), It.IsAny<CancellationToken>())).ThrowsAsync(new TaskCanceledException());
        var handler = new CorrectArticleWithAiHandler(Automation("clave").Object, Articles().Object, corrector.Object, Mock.Of<IArticleLinkChecker>());

        var result = await handler.HandleAsync(new CorrectArticleWithAiCommand(
            "Título", "Resumen", ContentBlockJson.Serialize([new ContentParagraphBlockDto { Text = "Hola" }]), [], Base, "a1"));

        Assert.Equal(ErrorType.Failure, result.Error!.Type);
        Assert.Contains("no respondió a tiempo", result.Error.Message);
    }

    [Fact]
    public async Task Corregir_sin_clave_de_IA_lo_dice_sin_llamar_a_la_IA()
    {
        var corrector = new Mock<IAiArticleCorrector>();
        var handler = new CorrectArticleWithAiHandler(Automation("  ").Object, Articles().Object, corrector.Object, Mock.Of<IArticleLinkChecker>());

        var result = await handler.HandleAsync(new CorrectArticleWithAiCommand("Título", "Resumen", "[]", [], Base, "a1"));

        Assert.Contains("La IA no está configurada", result.Error!.Message);
        corrector.VerifyNoOtherCalls();
    }
}

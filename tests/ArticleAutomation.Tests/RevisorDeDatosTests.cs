using System.Net;
using System.Text;
using System.Text.Json;
using Application.Articles;
using Application.DTOs.Automation;
using Application.DTOs.ContentBlocks;
using Application.Interfaces;
using Domain.Entities;
using Infrastructure.Ai;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace ArticleAutomation.Tests;

/// <summary>Revisor de datos independiente (cambio calidad-contenido-ia-y-anuncios).</summary>
public class RevisorDeDatosTests
{
    private const string Dudoso = "Pide la ayuda en la oficina de <strong>Guadalajara</strong>, Jalisco, antes de junio.";

    private static AutomationHarness Harness(params ArticleDataFinding[] findings)
    {
        var harness = new AutomationHarness();
        harness.Ai.Setup(a => a.GenerateAsync(It.IsAny<TopicGenerationRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                var article = TestArticles.Valid("Ayudas para placas solares");
                article.TotalTokens = 100;
                article.Blocks.Add(new ContentParagraphBlockDto { Text = Dudoso });
                return article;
            });
        harness.DataReviewer.Setup(r => r.ReviewAsync(It.IsAny<ArticleDataReviewRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ArticleDataReviewResult(findings, 40));
        return harness;
    }

    private static Task<AutomationRun?> Run(AutomationHarness harness) =>
        harness.CreateService().RunOnceAsync(AutomationTrigger.Manual, CancellationToken.None);

    [Fact]
    public async Task Las_observaciones_quedan_en_la_corrida_y_el_texto_no_cambia()
    {
        var harness = Harness(new ArticleDataFinding("lugar", "oficina de Guadalajara, Jalisco", "Es de México."));

        var run = await Run(harness);

        var article = Assert.Single(run!.GeneratedArticles);
        Assert.Equal("EnRevision", article.Status);
        Assert.True(article.DataReview!.Completed);
        var finding = Assert.Single(article.DataReview.Findings);
        Assert.Equal(("lugar", "oficina de Guadalajara, Jalisco", "Es de México."), (finding.Kind, finding.Quote, finding.Reason));
        Assert.Contains(harness.LastCreated!.Article.Blocks.OfType<ContentParagraphBlockDto>(), p => p.Text == Dudoso);
        Assert.Equal(140, run.TotalTokens);
    }

    [Fact]
    public async Task Los_datos_personales_del_borrador_se_avisan_en_la_corrida_sin_repetirlos()
    {
        var harness = Harness();
        harness.Ai.Setup(a => a.GenerateAsync(It.IsAny<TopicGenerationRequest>(), It.IsAny<CancellationToken>())).ReturnsAsync(() =>
        {
            var generated = TestArticles.Valid("Ayudas para placas solares");
            generated.Blocks.Add(new ContentParagraphBlockDto { Text = "Pregunta por Marta en el 612 345 678." });
            return generated;
        });

        var article = Assert.Single((await Run(harness))!.GeneratedArticles);

        var warning = Assert.Single(article.Warnings, w => w.Contains("un teléfono"));
        Assert.DoesNotContain("345", warning);
    }

    [Fact]
    public async Task Descarta_las_citas_que_no_estan_en_el_texto_y_las_repetidas()
    {
        var harness = Harness(
            new ArticleDataFinding("lugar", "Monterrey", "No sale en el texto."),
            new ArticleDataFinding("lugar", "Guadalajar", "Media palabra."),
            new ArticleDataFinding("cifra", "", "Sin cita."),
            new ArticleDataFinding("lugar", "«Guadalajara»", "Es de México."),
            new ArticleDataFinding("lugar", "guadalajara", "Otra vez."));

        var run = await Run(harness);

        Assert.Equal("Es de México.", Assert.Single(Assert.Single(run!.GeneratedArticles).DataReview!.Findings).Reason);
    }

    [Fact]
    public async Task Si_la_revision_falla_el_articulo_se_guarda_y_queda_como_no_revisado()
    {
        var harness = Harness();
        harness.DataReviewer.Setup(r => r.ReviewAsync(It.IsAny<ArticleDataReviewRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("503"));

        var run = await Run(harness);

        Assert.False(Assert.Single(run!.GeneratedArticles).DataReview!.Completed);
        Assert.Empty(run.Errors);
        Assert.Equal(AutomationRunStatus.Completado, run.Status);
    }

    [Fact]
    public async Task Al_detener_la_corrida_durante_la_revision_no_se_guarda_el_articulo()
    {
        var harness = Harness();
        harness.DataReviewer.Setup(r => r.ReviewAsync(It.IsAny<ArticleDataReviewRequest>(), It.IsAny<CancellationToken>()))
            .Returns(async (ArticleDataReviewRequest _, CancellationToken ct) =>
            {
                await harness.Lock.RequestStopAsync(CancellationToken.None);
                ct.ThrowIfCancellationRequested();
                return new ArticleDataReviewResult([]);
            });

        var run = await Run(harness);

        Assert.Equal(AutomationRunStatus.Detenido, run!.Status);
        harness.CreateArticle.Verify(h => h.HandleAsync(It.IsAny<CreateArticleCommand>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Un_articulo_fuera_de_estandar_se_revisa_al_guardarlo_igualmente()
    {
        var draft = TestArticles.Short("Fuera de estándar");
        var run = new AutomationRun
        {
            Id = "run1",
            PendingDecisions =
            [
                new()
                {
                    Id = "dec1", Kind = AutomationDecisionKind.Validacion, DraftJson = JsonSerializer.Serialize(draft),
                    LinkPlacementNotes = ["nota del reparto"]
                }
            ]
        };
        var harness = Harness();
        harness.State.Setup(s => s.GetRunAsync("run1")).ReturnsAsync(run);

        await harness.CreateService().ResolveDecisionAsync("run1", "dec1", continueCreating: true);

        var article = Assert.Single(run.GeneratedArticles);
        Assert.True(article.DataReview!.Completed);
        Assert.Equal(["nota del reparto"], article.LinkPlacementNotes);
        Assert.Equal(40, run.TotalTokens);
    }

    [Fact]
    public async Task El_revisor_recibe_el_texto_y_el_pais_pero_no_como_se_redacto()
    {
        ArticleDataReviewRequest? received = null;
        var harness = Harness().WithSettings(new AutomationSettings { BaseTopics = ["ayudas"], AutoStandards = false, Country = "es" })
            .WithDiscovery([new DiscoveredTopic { Title = "TEMA-DE-ORIGEN", Snippet = "FRAGMENTO-DE-SERPER", Source = "FUENTE-DE-SERPER" }]);
        harness.DataReviewer.Setup(r => r.ReviewAsync(It.IsAny<ArticleDataReviewRequest>(), It.IsAny<CancellationToken>()))
            .Callback<ArticleDataReviewRequest, CancellationToken>((request, _) => received = request)
            .ReturnsAsync(new ArticleDataReviewResult([]));
        await Run(harness);

        Assert.Equal("es", received!.CountryCode);
        received.ApiKey = "k";
        var (_, prompt) = await SendAsync("""{"observaciones": []}""", received);

        Assert.Contains("España (es)", prompt);
        Assert.Contains("Jalisco", prompt);
        Assert.DoesNotContain("TEMA-DE-ORIGEN", prompt);
        Assert.DoesNotContain("SERPER", prompt);
    }

    [Fact]
    public async Task Lee_las_observaciones_y_los_tokens_de_la_respuesta()
    {
        var (result, _) = await SendAsync(
            """{"observaciones": [{"tipo": "Lugar", "cita": " Jalisco ", "motivo": "Es de México."}, null, {"tipo": "otra cosa", "cita": "x"}]}""");

        Assert.Equal([new("lugar", "Jalisco", "Es de México."), new("dato", "x", "")], result.Findings);
        Assert.Equal(12, result.TotalTokens);
    }

    [Theory]
    [InlineData("no es json")]
    [InlineData("{}")]
    [InlineData("")]
    public async Task Una_respuesta_que_no_se_entiende_no_cuenta_como_revisada(string content) =>
        await Assert.ThrowsAsync<InvalidOperationException>(() => SendAsync(content));

    private static async Task<(ArticleDataReviewResult Result, string Prompt)> SendAsync(string content, ArticleDataReviewRequest? request = null)
    {
        var body = string.Empty;
        var chat = JsonSerializer.Serialize(new { choices = new[] { new { message = new { content } } }, usage = new { total_tokens = 12 } });
        var handler = new StubHttpMessageHandler(message =>
        {
            body = message.Content!.ReadAsStringAsync().GetAwaiter().GetResult();
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(chat, Encoding.UTF8, "application/json") };
        });
        var reviewer = new OpenAiCompatibleArticleDataReviewer(
            new HttpClient(handler), NullLogger<OpenAiCompatibleArticleDataReviewer>.Instance);

        var result = await reviewer.ReviewAsync(request ?? new ArticleDataReviewRequest { Title = "t", ApiKey = "k", CountryCode = "es" });

        using var json = JsonDocument.Parse(body);
        return (result, json.RootElement.GetProperty("messages")[1].GetProperty("content").GetString()!);
    }
}

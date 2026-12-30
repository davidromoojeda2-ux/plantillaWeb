using Application.DTOs.Automation;
using Application.DTOs.ContentBlocks;
using Application.Interfaces;
using Application.Services;
using Domain.Entities;
using Moq;

namespace ArticleAutomation.Tests;

/// <summary>Restos del asistente en lo que escribe la IA (cambio calidad-contenido-ia-y-anuncios).</summary>
public class RestosDeLaIaTests
{
    private static GeneratedArticle With(string paragraph)
    {
        var article = TestArticles.Valid("Noticia solar de prueba");
        article.Blocks.Add(new ContentParagraphBlockDto { Text = paragraph });
        return article;
    }

    private static string[] Found(string paragraph) => [.. AiResidueDetector.Find(With(paragraph)).Select(r => r.Text)];

    [Theory]
    [InlineData("Con esto ya puedes decidir. Espero que te sirva.", "Espero que te sirva")]
    [InlineData("Espero que esta guía te ayude a decidir.", "Espero que esta guía te ayude")]
    [InlineData("Como modelo de lenguaje, no puedo consultar precios.", "Como modelo de lenguaje")]
    [InlineData("Como IA, no puedo darte un precio.", "Como IA, no puedo")]
    [InlineData("Aquí tienes el artículo que pediste:", "Aquí tienes el artículo")]
    [InlineData("No tengo acceso a información actualizada sobre ayudas.", "No tengo acceso a información actualizada")]
    [InlineData("Si quieres, puedo ampliar esta sección.", "Si quieres, puedo ampliar")]
    [InlineData("Contacta con [nombre de la empresa] para pedir presupuesto.", "[nombre de la empresa]")]
    [InlineData("Espero que <strong>te sirva</strong>.", "Espero que te sirva")]
    public void Encuentra_el_resto_y_cita_el_texto_exacto(string paragraph, string expected) =>
        Assert.Equal([expected], Found(paragraph));

    [Theory]
    [InlineData("¿Y si no tengo acceso a la cubierta del edificio?")]
    [InlineData("Usan tecnologías como inteligencia artificial y sensores.")]
    [InlineData("Aquí tienes la tabla de precios por potencia.")]
    [InlineData("El instalador espera que le paguen al terminar.")]
    [InlineData("Según el informe [1], el precio baja [sic] cada año […].")]
    [InlineData("Producción [kWh], precio [€/kWh] y potencia [kWp].")]
    [InlineData("El kWh cuesta [DATO PENDIENTE: precio del kWh en 2026].")]
    [InlineData("Lo vimos en obra. [EXPERIENCIA PENDIENTE: caso de una vivienda]")]
    public void No_confunde_frases_ni_corchetes_normales(string paragraph) => Assert.Empty(Found(paragraph));

    [Fact]
    public void Mira_tambien_el_titulo_el_resumen_y_las_tablas_pero_no_el_codigo()
    {
        var article = TestArticles.Valid("Ayudas en [ciudad]");
        article.Summary = "Resumen para [nombre del lector].";
        article.Blocks = [
            new ContentTableBlockDto { Headers = ["Zona"], Rows = [["[provincia]"]] },
            new ContentCodeBlockDto { Code = "valores[indice]" }];

        Assert.Equal(
            [new("el título", "[ciudad]"), new("el resumen", "[nombre del lector]"), new("el bloque 1", "[provincia]")],
            AiResidueDetector.Find(article));
    }

    [Fact]
    public async Task Un_resto_provoca_otro_intento_y_la_correccion_lo_cita()
    {
        var requests = new List<TopicGenerationRequest>();
        var harness = new AutomationHarness();
        harness.Ai.Setup(a => a.GenerateAsync(It.IsAny<TopicGenerationRequest>(), It.IsAny<CancellationToken>()))
            .Callback<TopicGenerationRequest, CancellationToken>((request, _) => requests.Add(request))
            .ReturnsAsync(() => requests.Count == 1 ? With("Espero que te sirva.") : TestArticles.Valid("Noticia solar de prueba"));

        var run = await harness.CreateService().RunOnceAsync(AutomationTrigger.Manual, CancellationToken.None);

        Assert.Equal(2, requests.Count);
        Assert.Contains("«Espero que te sirva»", requests[1].CorrectionHint);
        Assert.Single(run!.GeneratedArticles);
    }
}

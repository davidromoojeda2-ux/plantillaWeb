using Application.DTOs.Automation;
using Application.DTOs.ContentBlocks;
using Application.Interfaces;
using Application.Services;

namespace ArticleAutomation.Tests;

public class ArticleCorrectionPipelineTests
{
    [Fact]
    public async Task Reintenta_Cuando_Quedan_Parrafos_Fuera_Del_Rango()
    {
        var source = Article("Párrafo inicial correcto para el artículo de prueba.");
        var shortParagraph = Article(Words(20));
        shortParagraph.LinkActions =
        [
            new ArticleLinkAction("replace", "https://example.com/roto", "/articulos/ok", "Mejor enlace")
        ];
        var corrected = Article(
            "Esta es la respuesta breve que abre el artículo. " + Words(50));

        var corrector = new StubCorrector(shortParagraph, corrected);

        var outcome = await ArticleCorrectionPipeline.CorrectAsync(
            source,
            ["Ajusta la introducción para que responda antes."],
            Plan(),
            Config(),
            corrector);

        Assert.Equal(2, corrector.Calls);
        Assert.Equal(2, outcome.Attempts);
        Assert.Empty(outcome.RemainingFindings);
        Assert.Contains(
            corrector.Requests[0].Issues,
            issue => issue.Contains("Ajusta la introducción", StringComparison.Ordinal));
        Assert.Contains(
            corrector.Requests[1].Issues,
            issue => issue.Contains("Bloque 1", StringComparison.Ordinal)
                     && issue.Contains("mínimo", StringComparison.Ordinal));
        Assert.Contains(
            outcome.Article.LinkActions,
            action => action.Type == "replace"
                      && action.Url == "https://example.com/roto"
                      && action.Replacement == "/articulos/ok");
    }

    [Fact]
    public async Task Normaliza_Los_Parrafos_Largos_Antes_De_Validar()
    {
        var source = Article(
            "Esta es la respuesta breve que abre el artículo. " + Words(50));
        var longParagraph = Article(string.Join(' ', Enumerable.Repeat(
            "Esta es una frase de ejemplo con diez palabras exactas.", 18)));

        var corrector = new StubCorrector(longParagraph);

        var outcome = await ArticleCorrectionPipeline.CorrectAsync(
            source, [], Plan(), Config(), corrector);

        Assert.Equal(1, corrector.Calls);
        Assert.Empty(outcome.RemainingFindings);
        Assert.True(outcome.Article.Blocks.Count > 1);
    }

    [Fact]
    public async Task Falla_Si_La_Ia_No_Devuelve_Bloques()
    {
        var source = Article("Párrafo inicial correcto para el artículo de prueba.");
        var corrector = new StubCorrector(new GeneratedArticle());

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            ArticleCorrectionPipeline.CorrectAsync(
                source, [], Plan(), Config(), corrector));
    }

    // ─── Las mismas normas que al generar (cambio redaccion-con-experiencia) ───

    private const string Gap = "[EXPERIENCIA PENDIENTE: caso de una avería del inversor]";
    private static readonly string Good = "Esta es la respuesta breve que abre el artículo. " + Words(50);

    private static ArticleCorrectionRequest ConfigWithCase() => new()
    {
        ApiKey = "k", Template = "news", Experience = Domain.Content.ExperienceMaterial.Create(
            "Chalet en Getafe", "No bajaba la factura", null, "Cambio de tarifa", "18 € menos al mes", null,
            Domain.Content.ExperienceOrigin.Propia, "Marta", false, null, DateTime.UtcNow)
    };

    [Fact]
    public async Task Un_titulo_corregido_demasiado_largo_se_reintenta_con_la_medida()
    {
        var tooLong = Article(Good);
        tooLong.Title = new string('a', 80);
        var corrector = new StubCorrector(tooLong, Article(Good));

        var outcome = await ArticleCorrectionPipeline.CorrectAsync(Article(Good), [], Plan(), Config(), corrector);

        Assert.Equal(2, corrector.Calls);
        Assert.Contains(corrector.Requests[1].Issues, i => i.Contains("80 caracteres"));
        Assert.Empty(outcome.RemainingErrors);
    }

    [Fact]
    public async Task Lo_que_sigue_sin_cumplir_se_devuelve_para_quien_corrige()
    {
        var tooLong = Article(Good);
        tooLong.Title = new string('a', 80);

        var outcome = await ArticleCorrectionPipeline.CorrectAsync(Article(Good), [], Plan(), Config(), new StubCorrector(tooLong));

        Assert.Contains("80 caracteres", Assert.Single(outcome.RemainingErrors));
    }

    [Fact]
    public async Task La_experiencia_que_escribio_una_persona_se_respeta_y_la_que_anade_la_IA_no()
    {
        const string human = "Instalamos las placas en junio. ";
        var invented = Article(human + "Según datos de la instalación, produjo 4.200 kWh. " + Words(45));
        var corrector = new StubCorrector(invented, Article(human + Words(45)));

        await ArticleCorrectionPipeline.CorrectAsync(Article(human + Words(45)), [], Plan(), Config(), corrector);

        var claim = Assert.Single(corrector.Requests[1].Issues, i => i.Contains("experiencia que nadie ha aportado"));
        Assert.Contains("Según datos de la instalación", claim);
        Assert.DoesNotContain(corrector.Requests[0].Issues, i => i.Contains("Instalamos"));
    }

    [Fact]
    public async Task Si_la_IA_borra_una_marca_sin_material_la_marca_vuelve_a_su_sitio()
    {
        var source = Article(Good);
        source.Blocks.Add(new ContentParagraphBlockDto { Text = Gap });
        source.Blocks.Add(new ContentParagraphBlockDto { Text = Words(50) });
        var corrected = Article(Good);
        corrected.Blocks.Add(new ContentParagraphBlockDto { Text = Words(50) });

        var outcome = await ArticleCorrectionPipeline.CorrectAsync(source, [], Plan(), Config(), new StubCorrector(corrected));

        Assert.Equal(Gap, Assert.IsType<ContentParagraphBlockDto>(outcome.Article.Blocks[1]).Text);
        Assert.Equal(3, outcome.Article.Blocks.Count);
    }

    [Fact]
    public async Task Con_material_la_marca_que_queda_se_reintenta_y_la_resuelta_no_vuelve()
    {
        var source = Article(Good);
        source.Blocks.Add(new ContentParagraphBlockDto { Text = Gap });
        var kept = Article(Good);
        kept.Blocks.Add(new ContentParagraphBlockDto { Text = Gap });
        var corrector = new StubCorrector(kept, Article("Esta es la respuesta breve que abre el artículo." + Case + " " + Words(35)));

        var outcome = await ArticleCorrectionPipeline.CorrectAsync(source, [], Plan(), ConfigWithCase(), corrector);

        Assert.Equal(2, corrector.Calls);
        Assert.Contains(corrector.Requests[1].Issues, i => i.Contains(Gap));
        Assert.Single(outcome.Article.Blocks);
    }

    private const string Case = " En un chalet de Getafe la factura no bajaba y, con otra tarifa, son 18 € menos.";

    [Fact]
    public async Task Con_material_borrar_la_marca_sin_escribir_el_caso_se_reintenta_y_la_marca_vuelve()
    {
        var source = Article(Good);
        source.Blocks.Add(new ContentParagraphBlockDto { Text = Gap });
        var corrector = new StubCorrector(Article(Good));

        var outcome = await ArticleCorrectionPipeline.CorrectAsync(source, [], Plan(), ConfigWithCase(), corrector);

        Assert.Equal(3, corrector.Calls);
        Assert.Equal(Gap, Assert.IsType<ContentParagraphBlockDto>(outcome.Article.Blocks[^1]).Text);
        Assert.Contains(Gap, Assert.Single(outcome.RemainingErrors));
    }

    [Fact]
    public async Task Una_marca_repetida_vuelve_tantas_veces_como_estaba()
    {
        const string source = "[FUENTE PENDIENTE: enlace]";
        var original = Article(Good);
        original.Blocks.Add(new ContentParagraphBlockDto { Text = source });
        original.Blocks.Add(new ContentParagraphBlockDto { Text = Words(50) });
        original.Blocks.Add(new ContentParagraphBlockDto { Text = source });
        var corrected = Article(Good);
        corrected.Blocks.Add(new ContentParagraphBlockDto { Text = source });
        corrected.Blocks.Add(new ContentParagraphBlockDto { Text = Words(50) });

        var outcome = await ArticleCorrectionPipeline.CorrectAsync(original, [], Plan(), Config(), new StubCorrector(corrected));

        Assert.Equal(2, outcome.Article.Blocks.OfType<ContentParagraphBlockDto>().Count(p => p.Text == source));
    }

    [Fact]
    public async Task Una_marca_del_resumen_no_se_pierde()
    {
        var original = Article(Good);
        original.Summary = "La batería cuesta [DATO PENDIENTE: precio medio con fuente] y dura más de diez años con un uso normal.";
        var corrected = Article(Good);

        var outcome = await ArticleCorrectionPipeline.CorrectAsync(original, [], Plan(), Config(), new StubCorrector(corrected));

        Assert.Equal(original.Summary, outcome.Article.Summary);
    }

    [Fact]
    public async Task Lo_que_la_IA_no_puede_tocar_no_se_reintenta()
    {
        ContentFaqBlockDto faq() => new() { Questions = [new() { Question = "¿Falla mucho?", Answer = $"Te lo contamos con un tono cercano. {Gap}" }] };
        var source = Article(Good);
        source.Blocks.Add(faq());
        var corrected = Article(Good);
        corrected.Blocks.Add(faq());
        var corrector = new StubCorrector(corrected);

        var outcome = await ArticleCorrectionPipeline.CorrectAsync(source, [], Plan(), ConfigWithCase(), corrector);

        Assert.Equal(1, corrector.Calls);
        Assert.Empty(outcome.RemainingErrors);
        Assert.DoesNotContain(corrector.Requests[0].Issues, i => i.Contains("tono"));
    }

    private static GeneratedArticle Article(string text) => new()
    {
        Title = "Título solar de prueba",
        Summary = "Resumen suficientemente largo para validar el artículo con la medida del panel SEO.",
        Tags = ["uno", "dos", "tres"],
        Blocks = [new ContentParagraphBlockDto { Text = text }]
    };

    private static ArticleCorrectionRequest Config() => new()
    {
        ApiKey = "k",
        Template = "news"
    };

    private static ArticleGenerationPlan Plan() => new(
        TargetWords: 800,
        MaxTokens: 4000,
        MinBlocks: 3,
        WordTolerancePercent: 20,
        MaxGenerationAttempts: 3,
        Template: "news",
        Tone: "neutral",
        Temperature: 0.3,
        IncludeList: false,
        IncludeTable: false,
        IncludeQuote: false,
        IncludeConclusion: false,
        IncludeFaq: false,
        IncludeCta: false,
        IncludeLinks: false,
        ParagraphStyles: null,
        Language: "es");

    private static string Words(int count) =>
        string.Join(' ', Enumerable.Repeat("palabra", count));

    private sealed class StubCorrector : IAiArticleCorrector
    {
        private readonly Queue<GeneratedArticle> _results;

        public StubCorrector(params GeneratedArticle[] results) =>
            _results = new Queue<GeneratedArticle>(results);

        public int Calls { get; private set; }

        public List<ArticleCorrectionRequest> Requests { get; } = [];

        public Task<GeneratedArticle> CorrectAsync(
            ArticleCorrectionRequest request, CancellationToken ct = default)
        {
            Calls++;
            Requests.Add(request);
            return Task.FromResult(_results.Count > 1 ? _results.Dequeue() : _results.Peek()); // la última se repite
        }
    }
}

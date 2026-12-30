using Application.DTOs.Automation;
using Application.DTOs.ContentBlocks;
using Application.Interfaces;
using Application.Seo;
using Application.Services;
using Domain.Entities;
using Moq;

namespace ArticleAutomation.Tests;

/// <summary>Lo que se rechaza de un texto escrito por la IA (cambio redaccion-con-experiencia, tarea 4).</summary>
public class NormasDelTextoGeneradoTests
{
    private const string Gap = "[EXPERIENCIA PENDIENTE: caso de una avería del inversor]";

    private static ArticleGenerationPlan Plan(bool requireExperience = false, string template = "news") => new(
        TargetWords: 1000, MaxTokens: 5000, MinBlocks: 5, WordTolerancePercent: 80, MaxGenerationAttempts: 2, Template: template,
        Tone: "amigable", Temperature: 0.5, IncludeList: false, IncludeTable: false, IncludeQuote: false, IncludeConclusion: false,
        IncludeFaq: false, IncludeCta: false, IncludeLinks: false, RequireExperience: requireExperience);

    private static IReadOnlyList<string> Errors(Action<GeneratedArticle> change, string? keyword = null, ArticleGenerationPlan? plan = null)
    {
        var article = TestArticles.Valid("Cómo limpiar placas solares");
        change(article);
        return GeneratedArticleValidator.Validate(article, plan ?? Plan(), keyword: keyword).Errors;
    }

    private static void Add(GeneratedArticle article, params string[] paragraphs) =>
        article.Blocks.AddRange(paragraphs.Select(text => new ContentParagraphBlockDto { Text = text }));

    // ─── Título y resumen ──────────────────────────────────────────────────

    [Fact]
    public void Un_titulo_demasiado_largo_se_rechaza_con_su_medida_y_el_maximo()
    {
        const string title = "Modelo de acta para aprobar una instalación solar en la comunidad: qué debe incluir y cómo redactarla";

        var error = Assert.Single(Errors(a => a.Title = title));

        Assert.Contains($"{title.Length} caracteres", error);
        Assert.Contains($"{SeoRules.MaxTitle}", error);
    }

    [Fact]
    public void Un_titulo_demasiado_corto_se_rechaza()
    {
        var error = Assert.Single(Errors(a => a.Title = "Placas solares"));

        Assert.Contains($"{SeoRules.MinTitle}", error);
    }

    [Fact]
    public void Un_titulo_que_no_cabe_con_el_nombre_del_sitio_se_rechaza_con_el_motivo_del_panel_SEO()
    {
        const string title = "Mantenimiento completo de placas solares en comunidades de Madrid";
        Assert.InRange(title.Length, 60, SeoRules.MaxTitle);

        var error = Assert.Single(Errors(a => a.Title = title));

        Assert.Contains($"Con «{SeoRules.TitleSuffix}» el título no cabe entero en Google", error);
    }

    [Theory]
    [InlineData(69)]
    [InlineData(209)]
    public void Un_resumen_fuera_de_medida_se_rechaza_con_el_rango_del_panel_SEO(int length)
    {
        var error = Assert.Single(Errors(a => a.Summary = new string('a', length)));

        Assert.Contains($"{length} caracteres", error);
        Assert.Contains($"entre {SeoRules.MinSummary} y {SeoRules.MaxSummary}", error);
    }

    [Fact]
    public void La_metadescripcion_ya_no_se_exige() => Assert.Empty(Errors(a => a.MetaDescription = string.Empty));

    // ─── Tono ──────────────────────────────────────────────────────────────

    [Theory] // Fugas reales de docs/auditoria-seo/content-review.md, §3.10.
    [InlineData("Aquí te contamos, con un tono cercano, todo lo que necesitas saber.", "con un tono cercano")]
    [InlineData("Esta es una guía cercana sobre las subvenciones.", "guía cercana")]
    [InlineData("Te explicamos de forma cercana cuánto duran las placas.", "de forma cercana")]
    [InlineData("Una guía práctica y didáctica para programar los electrodomésticos.", "guía práctica y didáctica")]
    [InlineData("Lo contamos de forma didáctica y sin tecnicismos.", "de forma didáctica")]
    public void Un_texto_que_anuncia_su_tono_se_rechaza_citando_la_frase(string paragraph, string leak)
    {
        var error = Assert.Single(Errors(a => Add(a, paragraph)));

        Assert.Contains(leak, error);
    }

    [Theory]
    [InlineData("Pide presupuesto a un instalador cercano a tu casa.")]
    [InlineData("Usa un paño de forma suave y sin presionar.")]
    [InlineData("La guía práctica del IDAE explica los trámites.")]
    [InlineData("Produces energía de forma amigable con el medio ambiente.")]
    public void Un_texto_normal_no_se_toma_por_un_anuncio_del_tono(string paragraph) => Assert.Empty(Errors(a => Add(a, paragraph)));

    [Theory]
    [InlineData("Descubre cómo ahorrar en la factura de la luz con placas solares y qué ayudas hay en tu comunidad.")]
    [InlineData("Analizamos el precio de las placas solares en España y cuánto tardan en amortizarse en una casa.")]
    [InlineData("Aprende a elegir la batería solar que necesitas según tu consumo y el tamaño de la instalación.")]
    [InlineData("Te explicamos qué es la compensación de excedentes y cuánto puedes ahorrar cada mes en la factura.")]
    public void Un_resumen_que_empieza_por_una_formula_se_rechaza(string summary)
    {
        var error = Assert.Single(Errors(a => a.Summary = summary));

        Assert.Contains("Empieza por la respuesta", error);
    }

    // ─── Repetición de la frase exacta ─────────────────────────────────────

    private const string Phrase = "subvenciones para placas solares por comunidad autónoma";

    private static GeneratedArticle Repeating(int times)
    {
        var article = TestArticles.Valid("Ayudas solares: cuánto dan en 2026", words: 1700 - times * 8);
        // Alterna mayúsculas y tildes: cuenta igual.
        Add(article, [.. Enumerable.Range(0, times).Select(i => i % 2 == 0 ? $"{Phrase}." : "Subvenciones para placas solares por comunidad autonoma.")]);
        return article;
    }

    [Fact]
    public void Repetir_demasiado_la_palabra_clave_se_rechaza_con_las_veces_y_el_maximo()
    {
        var errors = GeneratedArticleValidator.Validate(Repeating(10), Plan() with { TargetWords = 1700 }, keyword: Phrase).Errors;

        var error = Assert.Single(errors);
        Assert.Contains("10 veces", error);
        Assert.Contains("máximo es 5", error);
    }

    [Fact]
    public void Usar_la_palabra_clave_con_naturalidad_no_se_marca() =>
        Assert.Empty(GeneratedArticleValidator.Validate(Repeating(3), Plan() with { TargetWords = 1700 }, keyword: Phrase).Errors);

    [Fact]
    public void Sin_palabra_clave_cuenta_el_titulo_si_es_una_frase()
    {
        const string title = "Compensación de excedentes solares";

        var errors = Errors(a =>
        {
            a.Title = title;
            Add(a, [.. Enumerable.Repeat($"{title} en tu factura.", 6)]);
        });

        Assert.Contains("7 veces", Assert.Single(errors));
    }

    [Fact]
    public void El_nombre_corto_del_tema_se_puede_repetir() =>
        Assert.Empty(Errors(a => Add(a, [.. Enumerable.Repeat("Limpia las placas solares.", 12)]), keyword: "placas solares"));

    // ─── Experiencia ───────────────────────────────────────────────────────

    [Fact]
    public void Una_experiencia_inventada_se_rechaza_con_la_cita()
    {
        var errors = Errors(a => Add(a,
            "Una vivienda unifamiliar en Madrid instaló 3 kWp de potencia solar en 2022. Según datos de la instalación, produjo 4.200 kWh."));

        Assert.Contains(errors, e => e.Contains("Una vivienda unifamiliar en Madrid instaló 3 kWp"));
        Assert.All(errors, e => Assert.Contains("hipotético", e));
    }

    [Fact]
    public void Con_la_experiencia_exigida_tiene_que_haber_una_sola_marca()
    {
        var plan = Plan(requireExperience: true);

        Assert.Contains("[EXPERIENCIA PENDIENTE:", Assert.Single(Errors(_ => { }, plan: plan)));
        Assert.Empty(Errors(a => Add(a, Gap), plan: plan));
        Assert.Contains("2 marcas", Assert.Single(Errors(a => Add(a, Gap, Gap), plan: plan)));
    }

    [Fact]
    public void Sin_exigirla_el_articulo_no_lleva_marca()
    {
        Assert.Empty(Errors(_ => { }));
        Assert.Contains("Quita", Assert.Single(Errors(a => Add(a, Gap))));
    }

    [Fact]
    public void El_caso_practico_lleva_siempre_su_marca() =>
        Assert.Contains("[EXPERIENCIA PENDIENTE:", Assert.Single(Errors(_ => { }, plan: Plan(template: "case"))));

    [Fact]
    public void Un_parrafo_que_solo_es_una_marca_no_cuenta_como_corto_ni_se_une_a_otro()
    {
        var profile = ParagraphStyleProfile.Resolve("news", null, "es");
        List<ContentBlockDto> blocks =
        [
            new ContentParagraphBlockDto { Text = Gap },
            new ContentParagraphBlockDto { Text = string.Join(' ', Enumerable.Repeat("palabra", 45)) }
        ];

        Assert.Empty(ParagraphStyle.Analyze(blocks, profile));
        ParagraphNormalizer.Apply(blocks, profile, mergeShort: true);
        Assert.Equal(2, blocks.Count);
    }

    [Fact]
    public void La_marca_que_pide_un_caso_real_no_se_toma_por_experiencia_inventada() =>
        Assert.Empty(Errors(a => Add(a, "[EXPERIENCIA PENDIENTE: caso real de una vivienda con una avería del inversor]"), plan: Plan(requireExperience: true)));

    [Theory]
    [InlineData("Te lo contamos con tono cercano.")]
    [InlineData("Te lo contamos con un tono muy cercano.")]
    public void El_tono_se_detecta_tambien_sin_articulo_o_con_muy(string paragraph) =>
        Assert.Contains("tono", Assert.Single(Errors(a => Add(a, paragraph))));

    [Fact]
    public void Un_parrafo_largo_con_una_marca_no_se_parte_por_la_marca()
    {
        const string marker = "[DATO PENDIENTE: precio medio con IVA. Mejor de la CNMC o del IDAE]";
        var filler = string.Join(' ', Enumerable.Repeat("Una frase corta de cinco.", 14));
        List<ContentBlockDto> blocks = [new ContentParagraphBlockDto { Text = $"{filler} {marker} {filler}" }];

        ParagraphNormalizer.Apply(blocks, ParagraphStyleProfile.Resolve("news", null, "es"));

        Assert.Contains(blocks.OfType<ContentParagraphBlockDto>(), p => p.Text.Contains(marker));
    }

    // ─── En la automatización ──────────────────────────────────────────────

    [Fact]
    public async Task Un_titulo_largo_se_corrige_en_el_segundo_intento()
    {
        var harness = new AutomationHarness();
        var requests = new List<TopicGenerationRequest>();
        const string tooLong = "Modelo de acta para aprobar una instalación solar en la comunidad: qué debe incluir y cómo redactarla";
        harness.Ai.Setup(a => a.GenerateAsync(It.IsAny<TopicGenerationRequest>(), It.IsAny<CancellationToken>()))
            .Callback((TopicGenerationRequest r, CancellationToken _) => requests.Add(r))
            .ReturnsAsync(() => TestArticles.Valid(requests.Count == 1 ? tooLong : "Acta para aprobar placas solares"));

        var run = await harness.CreateService().RunOnceAsync(AutomationTrigger.Manual, CancellationToken.None);

        Assert.Equal(2, requests.Count);
        Assert.Contains($"{tooLong.Length} caracteres", requests[1].CorrectionHint);
        Assert.Equal("Acta para aprobar placas solares", Assert.Single(run!.GeneratedArticles).Title);
    }

    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 0)]
    public async Task La_corrida_pide_la_marca_segun_el_ajuste_y_la_deja_en_el_borrador(bool required, int gaps)
    {
        var harness = new AutomationHarness().WithSettings(AutomationHarness.DefaultSettings, requireExperience: required);
        TopicGenerationRequest? request = null;
        harness.Ai.Setup(a => a.GenerateAsync(It.IsAny<TopicGenerationRequest>(), It.IsAny<CancellationToken>()))
            .Callback((TopicGenerationRequest r, CancellationToken _) => request = r)
            .ReturnsAsync(() =>
            {
                var article = TestArticles.Valid("Averías del inversor solar");
                if (required) Add(article, Gap);
                return article;
            });

        var run = await harness.CreateService().RunOnceAsync(AutomationTrigger.Manual, CancellationToken.None);

        Assert.Equal(required, request!.RequireExperience);
        Assert.Single(run!.GeneratedArticles);
        Assert.Equal(gaps, harness.LastCreated!.Article.Blocks.OfType<ContentParagraphBlockDto>().Count(p => p.Text == Gap));
        Assert.Equal("EnRevision", harness.LastCreated.Article.Status);
    }

    [Fact]
    public async Task La_decision_pendiente_lleva_el_aviso_de_cifras_sin_fuente()
    {
        var harness = new AutomationHarness();
        harness.Ai.Setup(a => a.GenerateAsync(It.IsAny<TopicGenerationRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                var article = TestArticles.Valid("Corto");
                article.Blocks.Insert(1, new ContentParagraphBlockDto { Text = "La batería cuesta 4.500 € de media." });
                return article;
            });

        var run = await harness.CreateService().RunOnceAsync(AutomationTrigger.Manual, CancellationToken.None);

        var warning = Assert.Single(Assert.Single(run!.PendingDecisions).ValidationWarnings);
        Assert.Contains("bloque 2", warning);
        Assert.Contains("sin fuente", warning);
    }
}

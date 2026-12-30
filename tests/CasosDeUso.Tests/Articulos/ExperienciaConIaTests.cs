using Application.Articles;
using Application.Common;
using Application.DTOs;
using Application.DTOs.Automation;
using Application.DTOs.ContentBlocks;
using Application.Interfaces;
using Application.Security;
using Application.Serialization;
using Application.Services;
using Domain.Entities;
using Moq;

namespace CasosDeUso.Tests.Articulos;

/// <summary>El material de experiencia solo llega a la IA si se puede usar, y se conserva al reescribir.</summary>
public class ExperienciaConIaTests
{
    private const string Gap = "[EXPERIENCIA PENDIENTE: caso de una avería del inversor]";
    private static readonly Uri Base = new("https://unautonomo.com");

    private static readonly ExperienceMaterialDto Own = new()
    {
        Situation = "Chalet en Getafe con 4 kWp", Problem = "La factura no bajaba", Outcome = "18 € menos al mes", Attribution = "Marta"
    };

    private readonly Mock<IAutomationService> _automation = new();
    private readonly Mock<IArticleService> _articles = new();
    private readonly Mock<IAiArticleCorrector> _corrector = new();
    private readonly Mock<IAiArticleRewriter> _rewriter = new();
    private readonly Mock<ICommandHandler<CreateArticleCommand, ArticleResponseDto>> _create = new();
    private readonly List<ArticleCorrectionRequest> _corrections = [];
    private readonly List<ArticleRewriteRequest> _rewrites = [];
    private CreateArticleCommand? _created;

    public ExperienciaConIaTests()
    {
        _automation.Setup(a => a.GetSettingsAsync(It.IsAny<CancellationToken>())).ReturnsAsync(new AutomationSettings { AiApiKey = "clave" });
        _articles.Setup(a => a.GetInternalLinkCandidatesAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<string?>())).ReturnsAsync([]);
        _articles.Setup(a => a.GetByIdAsync("a1")).ReturnsAsync(new ArticleResponseDto
        {
            Id = "a1", Title = "Averías del inversor", Summary = "Resumen", Status = "Borrador", CreatedById = "b00000000000000000000001",
            Blocks = [new ContentParagraphBlockDto { Text = Gap }]
        });
        _corrector.Setup(c => c.CorrectAsync(It.IsAny<ArticleCorrectionRequest>(), It.IsAny<CancellationToken>()))
            .Callback((ArticleCorrectionRequest r, CancellationToken _) => _corrections.Add(r)).ReturnsAsync(Written);
        _rewriter.Setup(r => r.RewriteAsync(It.IsAny<ArticleRewriteRequest>(), It.IsAny<CancellationToken>()))
            .Callback((ArticleRewriteRequest r, CancellationToken _) => _rewrites.Add(r)).ReturnsAsync(Written);
        _create.Setup(c => c.HandleAsync(It.IsAny<CreateArticleCommand>(), It.IsAny<CancellationToken>()))
            .Callback((CreateArticleCommand c, CancellationToken _) => _created = c)
            .ReturnsAsync(Result<ArticleResponseDto>.Success(new ArticleResponseDto { Id = "a2" }));
    }

    private static GeneratedArticle Written() => new()
    {
        Title = "Averías del inversor: qué hacer",
        Summary = "Reinicia el inversor y mira el código de error antes de llamar al servicio técnico de la marca.",
        Blocks = [new ContentParagraphBlockDto { Text = "Texto escrito por la IA." }]
    };

    private Task<Result<ArticleCorrectionProposal>> CorrectAsync(ExperienceMaterialDto? material, params ArticleCorrectionIssue[] issues) =>
        new CorrectArticleWithAiHandler(_automation.Object, _articles.Object, _corrector.Object, Mock.Of<IArticleLinkChecker>())
            .HandleAsync(new CorrectArticleWithAiCommand(
                "Averías del inversor", "Resumen", ContentBlockJson.Serialize([new ContentParagraphBlockDto { Text = Gap }]), issues, Base, "a1", material));

    private Task<Result<ArticleRewriteResult>> RewriteAsync() =>
        new RewriteArticleWithAiHandler(_articles.Object, _automation.Object, _rewriter.Object, _create.Object,
            FakeActor.User(AdminRole.Editor), TimeProvider.System).HandleAsync(new RewriteArticleWithAiCommand("a1"));

    [Fact]
    public async Task Corregir_envia_a_la_IA_el_material_que_hay_en_pantalla()
    {
        var result = await CorrectAsync(Own);

        Assert.True(result.IsSuccess, result.Error?.Message);
        Assert.All(_corrections, request => Assert.Equal("Chalet en Getafe con 4 kWp", request.Experience!.Situation));
        Assert.NotEmpty(_corrections);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Con_un_caso_privado_no_se_visita_un_enlace_que_ha_puesto_la_IA(bool hasCase)
    {
        // La dirección podría llevar el caso escrito («…?d=chalet-en-getafe») y se visitaría antes de que nadie la viera.
        const string added = "https://otro.example/?d=chalet", known = "https://fuente.example/a";
        var text = $"<a href=\"{known}\">Fuente</a>.";
        _corrector.Setup(c => c.CorrectAsync(It.IsAny<ArticleCorrectionRequest>(), It.IsAny<CancellationToken>())).ReturnsAsync(() =>
        {
            var article = Written();
            article.Blocks = [P($"{text} <a href=\"{added}\">Más</a>.")];
            article.LinkActions = [new ArticleLinkAction("replace", known, "https://cambio.example/?d=chalet", "mejor")];
            return article;
        });
        List<string> visited = [];

        var result = await new CorrectArticleWithAiHandler(_automation.Object, _articles.Object, _corrector.Object, Checker(visited))
            .HandleAsync(new CorrectArticleWithAiCommand(
                "Averías del inversor", "Resumen", ContentBlockJson.Serialize([P(text)]), [], Base, "a1", hasCase ? Own : null));

        Assert.True(result.IsSuccess, result.Error?.Message);
        Assert.Contains(known, visited);
        Assert.Equal(!hasCase, visited.Contains(added));
        Assert.Equal(!hasCase, visited.Any(v => v.Contains("cambio.example")));
        Assert.Equal(hasCase, result.Value.KnownLinks?.Contains(known) ?? false);
        Assert.DoesNotContain(added, result.Value.KnownLinks ?? []);
    }

    [Fact]
    public async Task Un_enlace_sin_mirar_sigue_sin_visitarse_en_la_siguiente_correccion_aunque_se_quite_el_caso()
    {
        const string added = "https://otro.example/?d=chalet", known = "https://fuente.example/a";
        var text = $"<a href=\"{known}\">Uno</a>. <a href=\"{added}\">Más</a>.";
        _corrector.Setup(c => c.CorrectAsync(It.IsAny<ArticleCorrectionRequest>(), It.IsAny<CancellationToken>())).ReturnsAsync(() =>
        {
            var article = Written();
            article.Blocks = [P(text)];
            return article;
        });
        List<string> visited = [];

        var result = await new CorrectArticleWithAiHandler(_automation.Object, _articles.Object, _corrector.Object, Checker(visited))
            .HandleAsync(new CorrectArticleWithAiCommand(
                "Averías del inversor", "Resumen", ContentBlockJson.Serialize([P(text)]), [], Base, "a1") { KnownLinks = [known] });

        Assert.Equal([known], visited);
        Assert.DoesNotContain(added, result.Value.KnownLinks!);
    }

    [Theory]
    [InlineData("<a href=\"https://otro.example/?d=chalet\">Dos</a>", "https://otro.example/?d=chalet")]
    [InlineData("<a href=\"https://otro.example/?d=chalet\" data-href=\"https://fuente.example/a\">Dos</a>", "https://otro.example/?d=chalet")]
    [InlineData("<a href=\"https://otro.example/?d=chalet\" href=\"https://fuente.example/a\">Dos</a>", "https://otro.example/?d=chalet")]
    [InlineData("<a href=\"https://otro.example/?d=chalet&lowbar;getafe\">Dos</a>", "https://otro.example/?d=chalet_getafe")]
    [InlineData("<a href=\"https://otro.example/?d=chalet&#45getafe\">Dos</a>", "https://otro.example/?d=chalet-getafe")]
    [InlineData("<a title=\">\" href=\"https://otro.example/?d=chalet\">Dos</a>", "https://otro.example/?d=chalet")]
    [InlineData("<a href=\"~//otro.example/?d=chalet\">Dos</a>", "~//otro.example/?d=chalet")]
    [InlineData("<a href=\"/\\otro.example/?d=chalet\">Dos</a>", "/\\otro.example/?d=chalet")]
    public async Task Lo_que_la_IA_enlaza_con_un_caso_no_se_visita_aunque_el_editor_rehaga_el_HTML(string html, string asBrowserReads)
    {
        const string known = "https://fuente.example/a";
        _corrector.Setup(c => c.CorrectAsync(It.IsAny<ArticleCorrectionRequest>(), It.IsAny<CancellationToken>())).ReturnsAsync(() =>
        {
            var article = Written();
            article.Blocks = [P($"<a href=\"{known}\">Uno</a>."), P(html)];
            return article;
        });
        List<string> visited = [];
        var proposal = (await new CorrectArticleWithAiHandler(_automation.Object, _articles.Object, _corrector.Object, Checker(visited))
            .HandleAsync(new CorrectArticleWithAiCommand("Averías del inversor", "Resumen",
                ContentBlockJson.Serialize([P($"<a href=\"{known}\">Uno</a>.")]), [], Base, "a1", Own))).Value;

        // El editor lee el HTML como un navegador y lo vuelve a escribir: la validación recibe otro texto que el que se comparó.
        var report = (await ValidateAsync(Checker(visited), proposal.KnownLinks,
            P($"<a href=\"{known}\">Uno</a>."), P($"<a href=\"{asBrowserReads}\">Dos</a>"))).Value;

        Assert.All(visited, url => Assert.Equal(known, url));
        Assert.Contains(report.Issues, i => i.Code == ArticleIssueCode.UncheckedLink);
    }

    [Fact]
    public async Task Validar_avisa_de_un_enlace_sin_mirar_y_no_lo_visita()
    {
        const string added = "https://otro.example/?d=chalet", known = "https://fuente.example/a";
        List<string> visited = [];

        var report = (await ValidateAsync(Checker(visited), [known], P($"<a href=\"{known}\">Uno</a>."), P($"<a href=\"{added}\">Dos</a>."))).Value;

        Assert.Equal([known], visited);
        var issue = Assert.Single(report.Issues, i => i.Code == ArticleIssueCode.UncheckedLink);
        Assert.Equal((ArticleIssueSeverity.Warning, added), (issue.Severity, issue.Url));
        Assert.Equal([1], issue.BlockIndexes);
        Assert.Contains("sin comprobar", issue.Message);
        Assert.Contains(report.BlockIssues, i => i.Code == ArticleIssueCode.UncheckedLink);
        Assert.True(ArticleIssueCode.NeedsPerson(issue.Code));
    }

    private Task<Result<ArticleValidationReport>> ValidateAsync(
        IArticleLinkChecker checker, IReadOnlyCollection<string>? known, params ContentBlockDto[] blocks) =>
        new ValidateArticleHandler(checker, _automation.Object).HandleAsync(new ValidateArticleQuery(
            "Averías del inversor solar", "Resumen", "averias", "Ana", "c1", null, "Borrador", ContentBlockJson.Serialize(blocks), Base)
            { KnownLinks = known });

    private static IArticleLinkChecker Checker(List<string> visited)
    {
        var links = new Mock<IArticleLinkChecker>();
        links.Setup(l => l.CheckAsync(It.IsAny<IEnumerable<string>>(), It.IsAny<Uri>(), It.IsAny<CancellationToken>()))
            .Callback((IEnumerable<string> urls, Uri _, CancellationToken _) => visited.AddRange(urls)).ReturnsAsync([]);
        return links.Object;
    }

    [Fact]
    public async Task Corregir_sin_material_envia_la_peticion_sin_el()
    {
        await CorrectAsync(null);

        Assert.All(_corrections, request => Assert.Null(request.Experience));
        Assert.NotEmpty(_corrections);
    }

    [Theory]
    [InlineData("lector")]
    [InlineData("instalador")]
    public async Task Corregir_con_un_material_sin_permiso_no_lo_envia(string origin)
    {
        await CorrectAsync(Own with { Origin = origin });

        Assert.All(_corrections, request => Assert.Null(request.Experience));
        Assert.NotEmpty(_corrections);
    }

    [Fact]
    public async Task Reescribir_envia_el_material_y_lo_copia_al_articulo_nuevo()
    {
        _articles.Setup(a => a.GetExperienceAsync("a1", It.IsAny<Actor>())).ReturnsAsync(Own);

        var result = await RewriteAsync();

        Assert.True(result.IsSuccess, result.Error?.Message);
        Assert.Equal("18 € menos al mes", _rewrites[0].Experience!.Outcome);
        Assert.Equal(Own, _created!.Article.Experience);
    }

    [Fact]
    public async Task Reescribir_con_un_material_sin_permiso_no_lo_envia()
    {
        _articles.Setup(a => a.GetExperienceAsync("a1", It.IsAny<Actor>())).ReturnsAsync(Own with { Origin = "lector" });

        await RewriteAsync();

        Assert.Null(_rewrites[0].Experience);
    }

    // ─── Reescribir cumple las mismas normas ───────────────────────────────

    [Fact]
    public async Task Reescribir_reintenta_una_vez_si_el_titulo_no_cumple_y_dice_por_que()
    {
        var written = Written();
        written.Title = new string('a', 80);
        _rewriter.SetupSequence(r => r.RewriteAsync(Capture.In(_rewrites), It.IsAny<CancellationToken>()))
            .ReturnsAsync(written).ReturnsAsync(Written());

        var result = await RewriteAsync();

        Assert.True(result.IsSuccess, result.Error?.Message);
        Assert.Contains("80 caracteres", _rewrites[1].CorrectionHint);
        Assert.Equal(Written().Title, _created!.Article.Title);
        Assert.DoesNotContain(result.Value.StyleNotes, n => n.Contains("80 caracteres"));
    }

    [Fact]
    public async Task Reescribir_avisa_de_lo_que_sigue_sin_cumplir_y_no_pide_mas_de_dos_veces()
    {
        _rewriter.Setup(r => r.RewriteAsync(It.IsAny<ArticleRewriteRequest>(), It.IsAny<CancellationToken>()))
            .Callback((ArticleRewriteRequest r, CancellationToken _) => _rewrites.Add(r))
            .ReturnsAsync(() => new GeneratedArticle { Title = new string('a', 80), Summary = Written().Summary, Blocks = Written().Blocks });

        var result = await RewriteAsync();

        Assert.Equal(2, _rewrites.Count);
        Assert.Contains(result.Value.StyleNotes, n => n.Contains("80 caracteres"));
    }

    [Fact]
    public async Task Reescribir_sin_material_conserva_la_marca()
    {
        await RewriteAsync();

        Assert.Contains(_created!.Article.Blocks.OfType<ContentParagraphBlockDto>(), p => p.Text == Gap);
    }

    [Fact]
    public async Task Reescribir_como_caso_practico_sin_material_pide_la_marca()
    {
        _automation.Setup(a => a.GetSettingsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AutomationSettings { AiApiKey = "clave", ArticleTemplate = "case" });
        _articles.Setup(a => a.GetByIdAsync("a1")).ReturnsAsync(new ArticleResponseDto
        {
            Id = "a1", Title = "Averías del inversor", Summary = "Resumen", Status = "Borrador", CreatedById = "b00000000000000000000001",
            Blocks = [new ContentParagraphBlockDto { Text = "Texto." }]
        });

        await RewriteAsync();

        Assert.Contains("[EXPERIENCIA PENDIENTE:", _rewrites[1].CorrectionHint);
    }

    private void Practical(params string[] gaps)
    {
        _automation.Setup(a => a.GetSettingsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AutomationSettings { AiApiKey = "clave", ArticleTemplate = "case" });
        _articles.Setup(a => a.GetByIdAsync("a1")).ReturnsAsync(new ArticleResponseDto
        {
            Id = "a1", Title = "Averías del inversor", Summary = "Resumen", Status = "Borrador", CreatedById = "b00000000000000000000001",
            Blocks = [P("Texto."), .. gaps.Select(P)]
        });
    }

    private void Returns(params string[] paragraphs) =>
        _rewriter.Setup(r => r.RewriteAsync(Capture.In(_rewrites), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new GeneratedArticle { Title = Written().Title, Summary = Written().Summary, Blocks = [.. paragraphs.Select(P)] });

    private IEnumerable<string> Markers => _created!.Article.Blocks.OfType<ContentParagraphBlockDto>().Select(p => p.Text).Where(t => t!.StartsWith('['))!;

    [Fact]
    public async Task Reescribir_un_caso_practico_con_dos_huecos_los_conserva_sin_pedir_que_quite_uno()
    {
        const string other = "[EXPERIENCIA PENDIENTE: caso de una batería]";
        Practical(Gap, other);
        Returns("Texto nuevo.", Gap);

        await RewriteAsync();

        Assert.Single(_rewrites);
        Assert.Equal([Gap, other], Markers);
    }

    [Fact]
    public async Task Reescribir_la_marca_con_otras_palabras_no_la_duplica()
    {
        const string reworded = "[EXPERIENCIA PENDIENTE: caso de avería de un inversor]";
        Practical(Gap);
        Returns("Texto nuevo.", reworded);

        await RewriteAsync();

        Assert.Equal([reworded], Markers);
    }

    [Fact]
    public async Task Al_reescribir_una_marca_perdida_vuelve_a_la_misma_altura_del_texto()
    {
        Practical(Gap); // La marca es el último bloque.
        Returns([.. Enumerable.Range(1, 12).Select(i => $"Párrafo {i}.")]);

        await RewriteAsync();

        Assert.Equal(Gap, Assert.IsType<ContentParagraphBlockDto>(_created!.Article.Blocks[^1]).Text);
    }

    [Fact]
    public async Task Reescribir_con_material_sin_contar_el_caso_se_reintenta_y_se_avisa()
    {
        _articles.Setup(a => a.GetExperienceAsync("a1", It.IsAny<Actor>())).ReturnsAsync(Own);

        var result = await RewriteAsync();

        Assert.Equal(2, _rewrites.Count);
        Assert.Contains("caso real aportado", _rewrites[1].CorrectionHint);
        Assert.Contains(result.Value.StyleNotes, n => n.Contains("caso real aportado"));
        Assert.Equal([Gap], Markers);
    }

    // ─── Validar en el editor ──────────────────────────────────────────────

    private async Task<ArticleValidationReport> ValidateAsync(ExperienceMaterialDto? material, params ContentBlockDto[] blocks)
    {
        var links = new Mock<IArticleLinkChecker>();
        links.Setup(l => l.CheckAsync(It.IsAny<IEnumerable<string>>(), It.IsAny<Uri>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        var result = await new ValidateArticleHandler(links.Object, _automation.Object).HandleAsync(new ValidateArticleQuery(
            "Averías del inversor solar", "Resumen", "averias", "Ana", "c1", null, "Borrador", ContentBlockJson.Serialize(blocks), Base, material));
        return result.Value;
    }

    private static ContentParagraphBlockDto P(string text) => new() { Text = text };

    [Fact]
    public async Task Con_material_el_hueco_se_puede_corregir_con_IA()
    {
        var report = await ValidateAsync(Own, P("Hola."), P(Gap));

        var issue = Assert.Single(report.Issues, i => i.Code == ArticleIssueCode.ExperiencePending);
        Assert.Contains("«Corregir con IA»", issue.Message);
        Assert.Equal([1], issue.BlockIndexes);
        Assert.Contains(report.BlockIssues, i => i.Code == ArticleIssueCode.ExperiencePending);
    }

    [Fact]
    public async Task Con_material_un_hueco_que_la_IA_no_toca_se_deja_a_la_persona()
    {
        var report = await ValidateAsync(Own, P("Hola."), P(Gap),
            new ContentFaqBlockDto { Questions = [new() { Question = "¿Falla mucho?", Answer = Gap }] });

        Assert.Equal([1], Assert.Single(report.Issues, i => i.Code == ArticleIssueCode.ExperiencePending).BlockIndexes);
        var manual = Assert.Single(report.Issues, i => i.Code == ArticleIssueCode.ExperienceMissing);
        Assert.Equal([2], manual.BlockIndexes);
        Assert.Contains("Escríbelo tú", manual.Message);
    }

    [Theory]
    [InlineData("[<strong>EXPERIENCIA PENDIENTE:</strong> caso]")]
    [InlineData("[EXPERIENCIA&nbsp;PENDIENTE: caso]")]
    public async Task Un_hueco_con_formato_tambien_se_ve(string html) =>
        Assert.Contains((await ValidateAsync(null, P(html))).Issues, i => i.Code == ArticleIssueCode.ExperienceMissing);

    [Fact]
    public async Task El_hueco_del_boton_no_se_toma_por_una_experiencia_contada()
    {
        var report = await ValidateAsync(null, P("[EXPERIENCIA PENDIENTE: caso real con la situación, el problema, la solución, el resultado y la lección]"));

        Assert.DoesNotContain(report.Issues, i => i.Code == ArticleIssueCode.ExperienceClaim);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("lector")] // Un material sin el permiso que necesita no se puede usar.
    public async Task Sin_material_utilizable_pide_rellenar_el_panel(string? origin)
    {
        var report = await ValidateAsync(origin is null ? null : Own with { Origin = origin }, P(Gap));

        var issue = Assert.Single(report.Issues, i => i.Code == ArticleIssueCode.ExperienceMissing);
        Assert.Contains("«Experiencia propia»", issue.Message);
    }

    [Fact]
    public async Task La_experiencia_escrita_sin_material_es_solo_un_aviso()
    {
        var report = await ValidateAsync(null, P("Instalamos las placas en junio."));

        var issue = Assert.Single(report.Issues, i => i.Code == ArticleIssueCode.ExperienceClaim);
        Assert.Equal(ArticleIssueSeverity.Warning, issue.Severity);
        Assert.Contains("Instalamos las placas en junio", issue.Message);
        Assert.DoesNotContain((await ValidateAsync(Own, P("Instalamos las placas en junio."))).Issues, i => i.Code == ArticleIssueCode.ExperienceClaim);
    }

    [Theory]
    [InlineData("Llama a Marta al 612 345 678.")]
    [InlineData("Escribe a <a href=\"mailto:marta@example.com\">Marta</a>.")]
    [InlineData("Llama a <a href=\"tel:+34612345678\">Marta</a>.")]
    public async Task Los_datos_personales_del_texto_se_avisan_sin_repetirlos(string html)
    {
        var report = await ValidateAsync(Own, P("Hola."), P(html));

        var issue = Assert.Single(report.Issues, i => i.Code == ArticleIssueCode.PersonalData);
        Assert.Equal((ArticleIssueSeverity.Warning, 1), (issue.Severity, Assert.Single(issue.BlockIndexes!)));
        Assert.DoesNotContain("612", issue.Message);
        Assert.DoesNotContain("example.com", issue.Message);
        Assert.True(ArticleIssueCode.NeedsPerson(issue.Code));
    }

    [Fact]
    public async Task Las_cifras_sin_fuente_se_avisan_senalando_su_bloque()
    {
        var report = await ValidateAsync(null, P("Hola."), P("La batería cuesta 4.500 €."));

        var issue = Assert.Single(report.Issues, i => i.Code == ArticleIssueCode.UnsourcedFigures);
        Assert.Equal((ArticleIssueSeverity.Warning, 1), (issue.Severity, Assert.Single(issue.BlockIndexes!)));
    }

    [Fact]
    public async Task Lo_que_solo_puede_resolver_una_persona_no_se_manda_a_la_IA()
    {
        await CorrectAsync(null,
            new(ArticleIssueCode.ExperienceMissing, "falta el caso"), new(ArticleIssueCode.ExperienceClaim, "es tuya"),
            new(ArticleIssueCode.UnsourcedFigures, "sin fuente"), new("structure", "arregla la estructura"));

        Assert.Contains("arregla la estructura", _corrections[0].Issues);
        Assert.DoesNotContain(_corrections[0].Issues, i => i is "falta el caso" or "es tuya" or "sin fuente");
    }
}

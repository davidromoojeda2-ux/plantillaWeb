using Application.Articles;
using Application.Common;
using Application.DTOs;
using Application.Seo;
using Domain.Entities;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace Web.IntegrationTests.Admin;

/// <summary>
/// Validación, corrección y reescritura con IA y revisión SEO dentro del formulario de artículo (cambio <c>fase-7-formularios-blazor</c>,
/// tarea 6). Los casos de uso se simulan: aquí se prueba lo que el formulario manda, lo que enseña y lo que no hace (guardar).
/// </summary>
public partial class ArticleFormTests
{
    private const string BrokenUrl = "https://caido.example/fuente";
    private const string NewArticleId = "a00000000000000000000077";

    private sealed class RecordingQuery<TQuery, TResponse>(Func<TQuery, Result<TResponse>> respond) : IQueryHandler<TQuery, TResponse>
        where TQuery : IQuery<TResponse>
    {
        public List<TQuery> Received { get; } = [];

        public Task<Result<TResponse>> HandleAsync(TQuery query, CancellationToken ct = default)
        {
            Received.Add(query);
            return Task.FromResult(respond(query));
        }
    }

    /// <summary>Una validación que no termina hasta que la prueba lo diga: así se ve qué pasa mientras tarda.</summary>
    private sealed class GatedValidation : IQueryHandler<ValidateArticleQuery, ArticleValidationReport>
    {
        public List<ValidateArticleQuery> Received { get; } = [];
        public TaskCompletionSource<ArticleValidationReport> Gate { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public async Task<Result<ArticleValidationReport>> HandleAsync(ValidateArticleQuery query, CancellationToken ct = default)
        {
            Received.Add(query);
            return await Gate.Task;
        }
    }

    private static ArticleValidationReport Report(
        IEnumerable<ArticleValidationIssue>? issues = null, IEnumerable<ArticleValidationIssue>? blockIssues = null,
        IEnumerable<ArticleLinkCheckResult>? links = null, IEnumerable<string>? internalLinks = null) =>
        new([.. issues ?? []], [.. blockIssues ?? []], [], [], [.. links ?? []], new HashSet<string>(internalLinks ?? []));

    private static ArticleValidationIssue Issue(string code, string message, string severity = "error", string? field = null, int[]? blocks = null, string? url = null) =>
        new(severity, code, message, field, blocks, url);

    private static void AddReviewTools(IServiceCollection services)
    {
        services.AddSingleton<IQueryHandler<ReviewArticleSeoQuery, ArticleSeoReview>>(
            new RecordingQuery<ReviewArticleSeoQuery, ArticleSeoReview>(_ => new ArticleSeoReview([], [], 0, new InternalLinks([], [], null))));
        services.AddSingleton<IQueryHandler<ValidateArticleQuery, ArticleValidationReport>>(
            new RecordingQuery<ValidateArticleQuery, ArticleValidationReport>(_ => Report()));
        services.AddSingleton<ICommandHandler<CorrectArticleWithAiCommand, ArticleCorrectionProposal>>(
            new CommandDouble<CorrectArticleWithAiCommand, ArticleCorrectionProposal>(_ => Error.Failure("Sin IA en la prueba.")));
        services.AddSingleton<ICommandHandler<RewriteArticleWithAiCommand, ArticleRewriteResult>>(
            new CommandDouble<RewriteArticleWithAiCommand, ArticleRewriteResult>(_ => Error.Failure("Sin IA en la prueba.")));
        services.AddSingleton<ICommandHandler<RemoveBrokenLinksCommand, LinkEditResult>>(
            new CommandDouble<RemoveBrokenLinksCommand, LinkEditResult>(_ => new LinkEditResult(Body, 0, 0)));
        services.AddSingleton<ICommandHandler<ApplyLinkActionsCommand, LinkEditResult>>(
            new CommandDouble<ApplyLinkActionsCommand, LinkEditResult>(_ => new LinkEditResult(Body, 0, 0)));
    }

    private static Action<IServiceCollection> With<T>(T handler) where T : class => services => services.AddSingleton(typeof(T).GetInterfaces()
        .First(i => i.IsGenericType && (i.GetGenericTypeDefinition() == typeof(IQueryHandler<,>) || i.GetGenericTypeDefinition() == typeof(ICommandHandler<,>))), handler);

    private static Action<IServiceCollection> All(params Action<IServiceCollection>[] tools) => services => { foreach (var tool in tools) tool(services); };

    private static async Task<Setup> OpenReviewAsync(
        ArticleResponseDto? article, ArticleValidationReport? report = null, AdminRole role = AdminRole.Editor, Action<IServiceCollection>? tools = null)
    {
        var validate = new RecordingQuery<ValidateArticleQuery, ArticleValidationReport>(_ => report ?? Report());
        return await OpenAsync(article, role, tools: All(With(validate), tools ?? (_ => { })));
    }

    private static bool Disabled(Setup setup, string id) => setup.Form.Html().QuerySelector($"#{id}")!.HasAttribute("disabled");

    // ── Quién ve qué ──────────────────────────────────────────────────────

    [Theory]
    [InlineData(AdminRole.Editor, false, true, false)]
    [InlineData(AdminRole.Editor, true, true, true)]
    [InlineData(AdminRole.Autor, true, true, true)]
    [InlineData(AdminRole.Revisor, true, false, false)]
    public async Task Cada_rol_ve_los_paneles_de_revision_que_puede_usar(AdminRole role, bool saved, bool corrects, bool rewrites)
    {
        var article = saved ? (role == AdminRole.Revisor ? InReview() : Article()) : null;
        var report = Report([Issue("hierarchy", "No uses encabezados de nivel 1.", blocks: [0])]);
        var setup = await OpenReviewAsync(article, report, role);
        await setup.Form.ClickAsync("validate");

        Assert.True(setup.Form.Has("section[aria-labelledby=seoPanelTitle]"));
        Assert.True(setup.Form.Has("#validate"));
        Assert.Equal(corrects, setup.Form.Has("#correctAi"));
        Assert.Equal(rewrites, setup.Form.Has("#rewrite"));
    }

    [Fact]
    public async Task Un_articulo_nuevo_se_valida_pero_no_se_reescribe()
    {
        var setup = await OpenReviewAsync(null);

        Assert.True(setup.Form.Has("#validate"));
        Assert.False(setup.Form.Has("#rewrite"));
    }

    // ── Validar ───────────────────────────────────────────────────────────

    [Fact]
    public async Task Validar_manda_lo_que_hay_en_pantalla_sin_guardar()
    {
        var validate = new RecordingQuery<ValidateArticleQuery, ArticleValidationReport>(_ => Report());
        var setup = await OpenAsync(Article(), tools: With(validate));
        await setup.Form.ChangeAsync("title", "Un titular escrito en pantalla");
        await setup.Form.ChangeAsync("summary", "Otro resumen escrito en pantalla.");
        await setup.Form.ChangeAsync("slug", "otra-direccion");
        await setup.Form.ChangeAsync("coverUrl", "https://externa.example/portada.jpg");

        await setup.Form.ClickAsync("validate");

        var query = validate.Received.Single();
        Assert.Equal(("Un titular escrito en pantalla", "Otro resumen escrito en pantalla.", "otra-direccion"), (query.Title, query.Summary, query.Slug));
        Assert.Equal(("Ana", "c1", "https://externa.example/portada.jpg", "Borrador"), (query.Author, query.CategoryId, query.CoverImageUrl, query.Status));
        Assert.Equal(Body, query.BlocksJson);
        Assert.Equal(new Uri("http://localhost/"), query.BaseUri);
        Assert.Empty(setup.Update.Received);
        Assert.Empty(setup.Create.Received);
        Assert.Equal(["clearIssueMarks", "watchEdit"], setup.Module.Calls.Select(c => c.Identifier).Where(c => c is "clearIssueMarks" or "watchEdit"));
    }

    [Fact]
    public async Task Las_incidencias_salen_por_gravedad_y_marcan_los_bloques()
    {
        var blockIssue = Issue("empty", "El bloque está vacío.", blocks: [2]);
        var setup = await OpenReviewAsync(Article(), Report(
            [Issue("slug", "La dirección no es válida.", field: "slugInput"), Issue("hierarchy", "Hay dos encabezados seguidos.", "warning", blocks: [1])],
            [blockIssue]));

        await setup.Form.ClickAsync("validate");

        var text = setup.Form.Text("[data-validation-result]");
        Assert.Contains("Errores (1)", text);
        Assert.Contains("Avisos (1)", text);
        Assert.Contains("La dirección no es válida.", text);
        Assert.Equal(blockIssue, ((IEnumerable<ArticleValidationIssue>)setup.Module.Of("markIssues").Single().Args[0]!).Single());
    }

    [Fact]
    public async Task Lo_que_ya_dice_la_revision_SEO_no_sale_dos_veces()
    {
        var setup = await OpenReviewAsync(Article(), Report(
            [Issue("category", "Sin categoría principal asignada.", "warning", "categorySelect"),
             Issue("cover", "Sin imagen de portada asignada.", "warning", "coverImageUrlInput"),
             Issue("length", "El resumen debe tener al menos 20 caracteres.", field: "Summary"),
             Issue("link", "Enlace caído: /articulos/viejo (404).", url: "/articulos/viejo", blocks: [0])],
            internalLinks: ["/articulos/viejo"]));

        await setup.Form.ClickAsync("validate");

        var text = setup.Form.Text("[data-validation-result]");
        Assert.Contains("Sin problemas", text);
        Assert.Contains("se revisan en SEO", text);
        Assert.DoesNotContain("Sin categoría", text);
        Assert.DoesNotContain("portada", text);
        Assert.DoesNotContain("resumen debe", text);
        Assert.DoesNotContain("viejo", text);
        Assert.DoesNotContain("ni los enlaces", text); // hay uno roto: decir que están bien sería falso
        Assert.Contains("enlaces a otros artículos que no funcionan", text);
        Assert.False(setup.Form.Has("#correctAi"));
    }

    [Fact]
    public async Task Un_enlace_de_otra_web_con_articulos_en_la_ruta_si_sale_y_se_puede_quitar()
    {
        const string url = "https://www.otraweb.example/articulos/guia-solar";
        var setup = await OpenReviewAsync(Article(), Report(
            [Issue("link", $"Enlace caído: {url} (404).", url: url, blocks: [0])],
            links: [new ArticleLinkCheckResult(url, 404, "caido", null)]));

        await setup.Form.ClickAsync("validate");

        var text = setup.Form.Text("[data-validation-result]");
        Assert.Contains($"Enlace caído: {url} (404).", text);
        Assert.Contains("Quitar enlace", text);
        Assert.DoesNotContain("enlaces a otros artículos que no funcionan", text);
    }

    [Fact]
    public async Task Un_enlace_interno_que_no_es_de_un_articulo_si_sale_y_ni_se_quita_solo_ni_lo_corrige_la_IA()
    {
        var setup = await OpenReviewAsync(Article(), Report(
            [Issue("link", "Enlace interno roto: /info/borrada (404).", url: "/info/borrada", blocks: [0])],
            links: [new ArticleLinkCheckResult("/info/borrada", 404, "caido", null)], internalLinks: ["/info/borrada"]));

        await setup.Form.ClickAsync("validate");

        Assert.Contains("Enlace interno roto: /info/borrada (404).", setup.Form.Text("[data-validation-result]"));
        Assert.DoesNotContain("Quitar enlace", setup.Form.Text("[data-validation-result]"));
        Assert.False(setup.Form.Has("#correctAi"));
    }

    [Theory]
    [InlineData("caido", 404, true)]
    [InlineData("sin-respuesta", null, false)]
    [InlineData("error-servidor", 503, false)]
    public async Task Solo_se_ofrece_quitar_el_enlace_que_seguro_que_ya_no_existe(string status, int? code, bool offered)
    {
        var setup = await OpenReviewAsync(Article(), Report([Issue("link", "Enlace caído.", url: BrokenUrl, blocks: [0])],
            links: [new ArticleLinkCheckResult(BrokenUrl, code, status, null)]));

        await setup.Form.ClickAsync("validate");

        Assert.Equal(offered, setup.Form.Text("[data-validation-result]").Contains("Quitar enlace"));
    }

    [Fact]
    public async Task Cada_incidencia_lleva_al_campo_y_las_de_varios_bloques_recorren_cada_bloque()
    {
        var setup = await OpenReviewAsync(Article(), Report(
            [Issue("slug", "La dirección no es válida.", field: "slugInput"), Issue("empty", "Hay bloques vacíos.", blocks: [1, 3, 5])]));
        await setup.Form.ClickAsync("validate");

        await setup.Form.ClickTextAsync("Ir al campo");
        Assert.Equal("slug", setup.Module.Of("focusField").Single().Args[0]);

        Assert.Contains("Ir al bloque 2 (1 de 3)", setup.Form.Text("[data-validation-result]"));
        await setup.Form.ClickTextAsync("Ir al bloque");
        await setup.Form.ClickTextAsync("Ir al bloque");
        await setup.Form.ClickTextAsync("Ir al bloque");
        await setup.Form.ClickTextAsync("Ir al bloque");
        Assert.Equal([1, 3, 5, 1], setup.Module.Of("focusBlock").Select(c => (int)c.Args[0]!));
    }

    [Fact]
    public async Task Los_enlaces_comprobados_enseñan_su_codigo_HTTP()
    {
        var setup = await OpenReviewAsync(Article(), Report(links:
            [new ArticleLinkCheckResult(BrokenUrl, 404, "caido", null), new ArticleLinkCheckResult("https://sano.example/", 200, "ok", null),
             new ArticleLinkCheckResult("https://lento.example/", null, "sin-respuesta", "Tiempo agotado")]));

        await setup.Form.ClickAsync("validate");

        var links = setup.Form.Text("#validationLinks");
        Assert.Contains("Caído · 404", links);
        Assert.Contains("Correcto · 200", links);
        Assert.Contains("Sin respuesta", links);
        Assert.Contains("Enlaces comprobados (3)", setup.Form.Text("[data-validation-result]"));
    }

    [Fact]
    public async Task Mientras_tarda_enseña_el_progreso_y_el_resto_del_formulario_sigue_libre()
    {
        var gated = new GatedValidation();
        var setup = await OpenAsync(Article(), tools: With(gated));

        var running = setup.Form.ClickAsync("validate");
        await setup.Form.UntilAsync(() => gated.Received.Count == 1, "empieza a validar");

        Assert.True(setup.Form.Has("#validationWorking"));
        Assert.True(Disabled(setup, "validate"));
        Assert.False(Disabled(setup, "saveTop"));
        Assert.False(Disabled(setup, "title"));

        gated.Gate.SetResult(Report());
        await running;
        Assert.False(setup.Form.Has("#validationWorking"));
        Assert.False(Disabled(setup, "validate"));
    }

    [Fact]
    public async Task Una_respuesta_que_llega_tarde_no_marca_los_bloques_y_avisa_de_que_es_vieja()
    {
        var gated = new GatedValidation();
        var setup = await OpenAsync(Article(), tools: With(gated));

        var running = setup.Form.ClickAsync("validate");
        await setup.Form.UntilAsync(() => gated.Received.Count == 1, "empieza a validar");
        await setup.Form.RunAsync(() => Editor(setup).HandleEdited()); // se sigue escribiendo mientras tanto
        gated.Gate.SetResult(Report([Issue("empty", "Hay bloques vacíos.", blocks: [0])], [Issue("empty", "Hay bloques vacíos.", blocks: [0])]));
        await running;

        Assert.True(setup.Form.Has("#validationStale"));
        Assert.Empty(setup.Module.Of("markIssues"));
        Assert.Contains("Hay bloques vacíos.", setup.Form.Text("[data-validation-result]"));
    }

    [Fact]
    public async Task Si_se_sigue_escribiendo_despues_de_validar_avisa_de_que_el_resultado_es_de_una_version_anterior()
    {
        var setup = await OpenReviewAsync(Article(), Report([Issue("empty", "Hay bloques vacíos.", blocks: [0])]));
        await setup.Form.ClickAsync("validate");
        Assert.False(setup.Form.Has("#validationStale"));

        await setup.Form.RunAsync(() => Editor(setup).HandleEdited());
        Assert.Contains("versión anterior", setup.Form.Text("#validationStale"));

        await setup.Form.ClickAsync("validate");
        Assert.False(setup.Form.Has("#validationStale"));
    }

    // ── Quitar un enlace ──────────────────────────────────────────────────

    [Fact]
    public async Task Quitar_un_enlace_pide_confirmacion_cambia_el_cuerpo_sin_guardar_y_vuelve_a_validar()
    {
        var broken = Issue("link", $"Enlace caído: {BrokenUrl} (404).", url: BrokenUrl, blocks: [0]);
        var validate = new RecordingQuery<ValidateArticleQuery, ArticleValidationReport>(
            _ => Report([broken], links: [new ArticleLinkCheckResult(BrokenUrl, 404, "caido", null)]));
        var remove = new CommandDouble<RemoveBrokenLinksCommand, LinkEditResult>(_ => new LinkEditResult("""[{"type":"paragraph","text":"Hola"}]""", 1, 0));
        var setup = await OpenAsync(Article(), tools: All(With(validate), With(remove)));
        setup.Module.Results["replaceBody"] = true;
        await setup.Form.ClickAsync("validate");

        await setup.Form.ClickTextAsync("Quitar enlace");
        Assert.Empty(remove.Received); // sin confirmar, no se toca nada

        setup.Form.Js.Confirm = true;
        await setup.Form.ClickTextAsync("Quitar enlace");

        var command = remove.Received.Single();
        Assert.True(command.Confirmed);
        Assert.Equal([BrokenUrl], command.Urls);
        Assert.Equal(Body, command.BlocksJson);
        Assert.Single(setup.Module.Of("replaceBody"));
        Assert.Equal(2, validate.Received.Count);
        Assert.Contains("Enlace quitado", setup.Form.Text("#validationMessage"));
        Assert.Empty(setup.Update.Received);
    }

    [Fact]
    public async Task Si_se_escribe_mientras_se_comprueba_el_enlace_no_se_toca_el_cuerpo()
    {
        var report = Report([Issue("link", "Enlace caído.", url: BrokenUrl, blocks: [0])], links: [new ArticleLinkCheckResult(BrokenUrl, 404, "caido", null)]);
        var remove = new CommandDouble<RemoveBrokenLinksCommand, LinkEditResult>(_ => new LinkEditResult("[]", 1, 0)) { Gate = new() };
        var setup = await OpenReviewAsync(Article(), report, tools: With(remove));
        setup.Module.Results["replaceBody"] = true;
        setup.Form.Js.Confirm = true;
        await setup.Form.ClickAsync("validate");

        var removing = setup.Form.ClickTextAsync("Quitar enlace");
        await setup.Form.UntilAsync(() => remove.Received.Count == 1, "empieza a quitarlo");
        setup.Module.Results["readBody"] = """[{"type":"paragraph","text":"Hola, y algo más"}]""";
        remove.Gate.SetResult();
        await removing;

        Assert.Empty(setup.Module.Of("replaceBody"));
        Assert.Contains("Has seguido escribiendo", setup.Form.Text("#validationMessage"));
    }

    // ── Corregir con IA ───────────────────────────────────────────────────

    private static ArticleCorrectionProposal Proposal(params ProposedLinkAction[] actions) =>
        new("Título corregido por la IA", "Resumen corregido por la IA con una longitud suficiente.", [],
            """[{"type":"paragraph","text":"Texto corregido"}]""", actions, 0, 1);

    private static readonly ArticleValidationReport WithIssues = Report([
        Issue("hierarchy", "Hay dos encabezados seguidos.", "warning", blocks: [1]),
        Issue("status", "El estado no es reconocido.", "warning", "Status"),
        Issue("link", $"Enlace caído: {BrokenUrl} (404).", url: BrokenUrl, blocks: [0]),
        Issue("link", "Enlace restringido: https://lento.example/ (403).", "warning", url: "https://lento.example/", blocks: [0])]);

    [Fact]
    public async Task Corregir_con_IA_pone_titulo_resumen_y_cuerpo_en_pantalla_sin_guardar_y_vuelve_a_validar()
    {
        var correct = new CommandDouble<CorrectArticleWithAiCommand, ArticleCorrectionProposal>(_ => Proposal());
        var validate = new RecordingQuery<ValidateArticleQuery, ArticleValidationReport>(_ => WithIssues);
        var setup = await OpenAsync(Article(), tools: All(With(validate), With(correct)));
        setup.Module.Results["replaceBody"] = true;
        await setup.Form.ClickAsync("validate");
        setup.Form.Js.Confirm = true;

        await setup.Form.ClickAsync("correctAi");

        var command = correct.Received.Single();
        Assert.Equal((ArticleId, "Baterías para autoconsumo", Body), (command.ArticleId, command.Title, command.BlocksJson));
        Assert.Equal(["hierarchy", "link"], command.Issues.Select(i => i.Code)); // ni el estado ni el aviso de un enlace restringido
        Assert.Equal(BrokenUrl, command.Issues[1].Url);

        var html = setup.Form.Html();
        Assert.Equal("Título corregido por la IA", html.QuerySelector("#title")!.GetAttribute("value"));
        Assert.Contains("Resumen corregido", html.QuerySelector("#summary")!.GetAttribute("value"));
        Assert.Single(setup.Module.Of("replaceBody"));
        Assert.NotEmpty(setup.Module.Of("fieldsChanged")); // el editor cuenta los campos como cambios sin guardar
        Assert.Equal(2, validate.Received.Count);
        Assert.Contains("Revisa los cambios antes de guardar", setup.Form.Text("#validationMessage"));
        Assert.Empty(setup.Update.Received);
        Assert.Empty(setup.Create.Received);
        Assert.Empty(setup.Approve.Received);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Si_se_escribe_mientras_la_IA_trabaja_pregunta_antes_de_sustituirlo(bool accept)
    {
        var correct = new CommandDouble<CorrectArticleWithAiCommand, ArticleCorrectionProposal>(_ => Proposal()) { Gate = new() };
        var setup = await OpenReviewAsync(Article(), WithIssues, tools: With(correct));
        setup.Module.Results["replaceBody"] = true;
        setup.Form.Js.ConfirmWhen = question => accept || !question.StartsWith("Has seguido escribiendo", StringComparison.Ordinal);
        await setup.Form.ClickAsync("validate");

        var correcting = setup.Form.ClickAsync("correctAi");
        await setup.Form.UntilAsync(() => correct.Received.Count == 1, "empieza a corregir");
        await setup.Form.ChangeAsync("title", "Un titular mejor, escrito mientras tanto");
        correct.Gate.SetResult();
        await correcting;

        Assert.Contains(setup.Form.Js.Asked, q => q.StartsWith("Has seguido escribiendo", StringComparison.Ordinal));
        Assert.Equal(accept ? "Título corregido por la IA" : "Un titular mejor, escrito mientras tanto",
            setup.Form.Html().QuerySelector("#title")!.GetAttribute("value"));
        Assert.Equal(accept ? 1 : 0, setup.Module.Of("replaceBody").Count());
        if (!accept) Assert.Contains("se queda lo que has escrito", setup.Form.Text("#validationMessage"));
    }

    [Fact]
    public async Task Los_enlaces_que_la_IA_deja_sin_visitar_no_se_visitan_hasta_que_la_persona_valida()
    {
        const string added = "https://otro.example/?d=chalet";
        var correct = new CommandDouble<CorrectArticleWithAiCommand, ArticleCorrectionProposal>(_ => Proposal() with { UnvisitedLinks = [added] });
        var validate = new RecordingQuery<ValidateArticleQuery, ArticleValidationReport>(_ => WithIssues);
        var setup = await OpenAsync(Article(), tools: All(With(validate), With(correct)));
        setup.Module.Results["replaceBody"] = true;
        setup.Form.Js.Confirm = true;
        await setup.Form.ClickAsync("validate");

        await setup.Form.ClickAsync("correctAi");
        await setup.Form.ClickAsync("correctAi");
        await setup.Form.ClickAsync("validate");

        Assert.Equal([], correct.Received[0].UnvisitedLinks);
        Assert.Equal([added], correct.Received[1].UnvisitedLinks);
        Assert.Equal([0, 1, 1, 0], validate.Received.Select(q => q.UnvisitedLinks.Count));
    }

    [Fact]
    public async Task Validar_y_corregir_llevan_el_caso_que_hay_en_pantalla_sin_guardar()
    {
        var validate = new RecordingQuery<ValidateArticleQuery, ArticleValidationReport>(_ => Report([
            Issue(ArticleIssueCode.ExperiencePending, "Falta redactar la experiencia.", "warning", blocks: [1]),
            Issue(ArticleIssueCode.UnsourcedFigures, "Cifras sin fuente en el bloque 1.", "warning", blocks: [0])]));
        var correct = new CommandDouble<CorrectArticleWithAiCommand, ArticleCorrectionProposal>(
            _ => Proposal() with { RemainingErrors = ["El título tiene 80 caracteres."] });
        var setup = await OpenAsync(Article(), tools: All(With(validate), With(correct)));
        setup.Module.Results["replaceBody"] = true;
        setup.Form.Js.Confirm = true;
        await setup.Form.ChangeAsync("experienceSituation", "Chalet en Getafe con 4 kWp");

        await setup.Form.ClickAsync("validate");
        await setup.Form.ClickAsync("correctAi");

        Assert.Equal("Chalet en Getafe con 4 kWp", validate.Received[0].Experience!.Situation);
        var command = correct.Received.Single();
        Assert.Equal("Chalet en Getafe con 4 kWp", command.Experience!.Situation);
        Assert.Equal([ArticleIssueCode.ExperiencePending], command.Issues.Select(i => i.Code)); // la fuente la pone una persona
        Assert.Contains("El título tiene 80 caracteres", setup.Form.Text("#validationMessage"));
    }

    [Fact]
    public async Task Si_todo_lo_tiene_que_resolver_una_persona_no_se_ofrece_la_IA()
    {
        var setup = await OpenReviewAsync(Article(), Report([
            Issue(ArticleIssueCode.ExperienceMissing, "Falta un caso real.", "warning", blocks: [0]),
            Issue(ArticleIssueCode.ExperienceClaim, "Cuenta una experiencia.", "warning", blocks: [0])]));

        await setup.Form.ClickAsync("validate");

        Assert.False(setup.Form.Has("#correctAi"));
    }

    [Fact]
    public async Task Corregir_con_IA_sin_confirmar_no_hace_nada()
    {
        var correct = new CommandDouble<CorrectArticleWithAiCommand, ArticleCorrectionProposal>(_ => Proposal());
        var setup = await OpenReviewAsync(Article(), WithIssues, tools: With(correct));
        await setup.Form.ClickAsync("validate");

        await setup.Form.ClickAsync("correctAi");

        Assert.Empty(correct.Received);
        Assert.Contains("La IA reescribirá", setup.Form.Js.Asked.Single());
        Assert.Empty(setup.Module.Of("replaceBody"));
    }

    [Fact]
    public async Task Los_cambios_de_enlaces_de_la_IA_se_confirman_aparte_y_solo_los_comprobados()
    {
        var remove = new ProposedLinkAction("remove", BrokenUrl, null, "caído", true, "Enlace caído confirmado.");
        var dudoso = new ProposedLinkAction("replace", "https://otro.example/", "https://nuevo.example/", null, false, "El reemplazo no responde.");
        var correct = new CommandDouble<CorrectArticleWithAiCommand, ArticleCorrectionProposal>(_ => Proposal(remove, dudoso));
        var apply = new CommandDouble<ApplyLinkActionsCommand, LinkEditResult>(_ => new LinkEditResult("""[{"type":"paragraph","text":"Sin enlace"}]""", 1, 0));
        var setup = await OpenReviewAsync(Article(), WithIssues, tools: All(With(correct), With(apply)));
        setup.Module.Results["replaceBody"] = true;
        await setup.Form.ClickAsync("validate");
        setup.Form.Js.Confirm = true;

        await setup.Form.ClickAsync("correctAi");

        Assert.Equal(2, setup.Form.Js.Asked.Count);
        Assert.Contains(BrokenUrl, setup.Form.Js.Asked[1]);
        Assert.DoesNotContain("otro.example", setup.Form.Js.Asked[1]);
        var action = Assert.Single(apply.Received.Single().Actions);
        Assert.Equal(("remove", BrokenUrl), (action.Type, action.Url));
        Assert.True(apply.Received.Single().Confirmed);
        Assert.Equal(2, setup.Module.Of("replaceBody").Count());
        Assert.Empty(setup.Update.Received);
    }

    [Fact]
    public async Task Rechazar_los_cambios_de_enlaces_no_llama_a_aplicarlos()
    {
        var remove = new ProposedLinkAction("remove", BrokenUrl, null, "caído", true, "Enlace caído confirmado.");
        var correct = new CommandDouble<CorrectArticleWithAiCommand, ArticleCorrectionProposal>(_ => Proposal(remove));
        var apply = new CommandDouble<ApplyLinkActionsCommand, LinkEditResult>(_ => new LinkEditResult(Body, 1, 0));
        var setup = await OpenReviewAsync(Article(), WithIssues, tools: All(With(correct), With(apply)));
        setup.Module.Results["replaceBody"] = true;
        await setup.Form.ClickAsync("validate");
        setup.Form.Js.ConfirmWhen = question => !question.StartsWith("La IA propone", StringComparison.Ordinal);

        await setup.Form.ClickAsync("correctAi");

        Assert.Empty(apply.Received);
        Assert.Single(setup.Module.Of("replaceBody"));
        Assert.Contains("No se han aplicado los cambios de enlaces", setup.Form.Text("#validationMessage"));
    }

    [Fact]
    public async Task Si_la_IA_falla_no_se_cambia_nada_y_el_error_dice_que_pasa()
    {
        var correct = new CommandDouble<CorrectArticleWithAiCommand, ArticleCorrectionProposal>(
            _ => Error.Validation("La IA no está configurada. Añade una clave en la configuración de automatización."));
        var setup = await OpenReviewAsync(Article(), WithIssues, tools: With(correct));
        await setup.Form.ClickAsync("validate");
        setup.Form.Js.Confirm = true;

        await setup.Form.ClickAsync("correctAi");

        Assert.Contains("La IA no está configurada", setup.Form.Text("#validationMessage"));
        Assert.Empty(setup.Module.Of("replaceBody"));
        Assert.Equal("Baterías para autoconsumo", setup.Form.Html().QuerySelector("#title")!.GetAttribute("value"));
    }

    [Fact]
    public async Task Si_el_editor_no_acepta_el_cuerpo_de_la_IA_el_titulo_y_el_resumen_se_quedan_como_estaban()
    {
        var correct = new CommandDouble<CorrectArticleWithAiCommand, ArticleCorrectionProposal>(_ => Proposal());
        var setup = await OpenReviewAsync(Article(), WithIssues, tools: With(correct)); // replaceBody devuelve false
        await setup.Form.ClickAsync("validate");
        setup.Form.Js.Confirm = true;

        await setup.Form.ClickAsync("correctAi");

        Assert.Contains("No se ha cambiado nada", setup.Form.Text("#validationMessage"));
        Assert.Equal("Baterías para autoconsumo", setup.Form.Html().QuerySelector("#title")!.GetAttribute("value"));
        Assert.Empty(setup.Module.Of("fieldsChanged"));
    }

    // ── Reescribir con IA ─────────────────────────────────────────────────

    [Fact]
    public async Task Reescribir_avisa_de_lo_que_hace_y_al_terminar_enlaza_al_articulo_nuevo()
    {
        var rewrite = new CommandDouble<RewriteArticleWithAiCommand, ArticleRewriteResult>(
            _ => new ArticleRewriteResult(Article(a => a.Id = NewArticleId), ["Hay 2 párrafos largos."]));
        var setup = await OpenReviewAsync(Article(), tools: With(rewrite));
        Assert.Contains("a partir de lo que está guardado", setup.Form.Text("section[aria-labelledby=rewriteTitle]"));
        Assert.False(setup.Form.Has("#rewriteDirty"));
        setup.Form.Js.Confirm = true;

        await setup.Form.ClickAsync("rewrite");

        Assert.Equal(ArticleId, rewrite.Received.Single().Id);
        Assert.Contains("artículo nuevo en revisión", setup.Form.Js.Asked.Single());
        Assert.Equal($"/admin/articulos/editar/{NewArticleId}", setup.Form.Html().QuerySelector("#rewriteResult a")!.GetAttribute("href"));
        Assert.Contains("Hay 2 párrafos largos.", setup.Form.Text("section[aria-labelledby=rewriteTitle]"));
        Assert.Empty(setup.Update.Received);
    }

    [Fact]
    public async Task Reescribir_con_cambios_sin_guardar_lo_dice_antes_de_empezar()
    {
        var rewrite = new CommandDouble<RewriteArticleWithAiCommand, ArticleRewriteResult>(_ => Error.Failure("x"));
        var setup = await OpenReviewAsync(Article(), tools: With(rewrite));
        await setup.Form.RunAsync(() => Editor(setup).HandleDirtyChanged(true));

        Assert.Contains("no se tendrán en cuenta", setup.Form.Text("#rewriteDirty"));
        await setup.Form.ClickAsync("rewrite");

        Assert.Contains("sin tus cambios pendientes", setup.Form.Js.Asked.Single());
        Assert.Empty(rewrite.Received); // y sin confirmar, no se reescribe
    }

    [Fact]
    public async Task Si_reescribir_falla_enseña_el_error_y_no_enlaza_a_nada()
    {
        var rewrite = new CommandDouble<RewriteArticleWithAiCommand, ArticleRewriteResult>(
            _ => Error.Validation("La IA no está configurada. Añade una clave en la configuración de automatización."));
        var setup = await OpenReviewAsync(Article(), tools: With(rewrite));
        setup.Form.Js.Confirm = true;

        await setup.Form.ClickAsync("rewrite");

        Assert.Contains("La IA no está configurada", setup.Form.Text("#rewriteMessage"));
        Assert.False(setup.Form.Has("#rewriteResult"));
    }

    // ── Revisión SEO ──────────────────────────────────────────────────────

    [Fact]
    public async Task La_revision_SEO_lee_lo_que_hay_en_pantalla_y_la_vista_previa_sigue_lo_que_se_escribe()
    {
        var review = new RecordingQuery<ReviewArticleSeoQuery, ArticleSeoReview>(_ => new ArticleSeoReview([], [], 0, new InternalLinks([], [], null)));
        var setup = await OpenAsync(Article(), tools: With(review));
        await setup.Form.UntilAsync(() => review.Received.Count == 1, "se revisa solo al abrir un artículo guardado");
        Assert.Equal(ArticleId, review.Received.Single().ArticleId);

        await setup.Form.RaiseAsync("title", "oninput", new ChangeEventArgs { Value = "Un titular que se está escribiendo" });
        await setup.Form.RaiseAsync("summary", "oninput", new ChangeEventArgs { Value = "abc" });
        Assert.Contains("Un titular que se está escribiendo", setup.Form.Text("[data-preview-title]"));
        Assert.Contains("abc", setup.Form.Text("[data-preview-description]"));
        Assert.Contains("3 de 500", setup.Form.Text("#summaryCount"));
        Assert.Equal("Baterías para autoconsumo", setup.Form.Html().QuerySelector("#title")!.GetAttribute("value")); // el campo no se repinta

        await setup.Form.ChangeAsync("slug", "direccion-nueva");
        await setup.Form.ClickTextAsync("Revisar");

        var draft = review.Received.Last().Draft;
        Assert.Equal(("Un titular que se está escribiendo", "abc"), (draft.Title, draft.Summary)); // también lo que aún no salió del campo
        Assert.Equal(("c1", "direccion-nueva"), (draft.CategoryId, draft.Slug));
        Assert.Equal(1, draft.Blocks!.Count);
        Assert.Equal(["solar", "baterías"], draft.Tags);
    }

    [Theory]
    [InlineData("Summary", "summary")]
    [InlineData("titleInput", "title")]
    [InlineData("coverImageUrlInput", "coverUrl")]
    [InlineData("categorySelect", "category")]
    [InlineData("contentBlocksEditor", "contentBlocksEditor")]
    public async Task Un_aviso_de_SEO_lleva_al_campo_o_al_cuerpo(string field, string id)
    {
        var review = new RecordingQuery<ReviewArticleSeoQuery, ArticleSeoReview>(_ => new ArticleSeoReview(
            [new SeoIssue("x", SeoSeverity.Warning, "Un aviso.", field)], [], 0, new InternalLinks([], [], null)));
        var setup = await OpenAsync(Article(), tools: With(review));
        await setup.Form.UntilAsync(() => review.Received.Count == 1, "se revisa al abrir");

        await setup.Form.ClickTextAsync("Ir al campo");

        Assert.Equal(id, setup.Module.Of("focusField").Single().Args[0]);
    }
}

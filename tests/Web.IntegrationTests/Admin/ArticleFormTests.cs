using System.Globalization;
using Application.Articles;
using Application.Authors;
using Application.Common;
using Application.DTOs;
using Application.DTOs.ContentBlocks;
using Application.Interfaces;
using Application.Media;
using Application.Realtime;
using Application.Security;
using Application.Services;
using Domain.Entities;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using paginaWeb.Components.Admin;
using paginaWeb.Components.Admin.Articles;
using paginaWeb.Components.Admin.Media;
using paginaWeb.Helpers;

namespace Web.IntegrationTests.Admin;

/// <summary>
/// Formulario de artículo en Blazor (cambio <c>fase-7-formularios-blazor</c>, tarea 5), con eventos reales, el editor y los casos
/// de uso simulados. Las reglas de guardado se prueban en los casos de uso y, con la base real, en <c>SaveRulesTests</c>.
/// </summary>
public partial class ArticleFormTests
{
    private const string Body = """[{"type":"paragraph","text":"Hola"}]""";
    private const string ArticleId = "a00000000000000000000010";
    private const string DocA = "d00000000000000000000001";
    private const string DocB = "d00000000000000000000002";
    private const string DocC = "d00000000000000000000003";
    private const string ImageA = "e00000000000000000000001";
    private const string ImageB = "e00000000000000000000002";
    private static readonly DateTime Opened = new(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Later = Opened.AddMinutes(5).AddTicks(1234); // con más precisión que los milisegundos de MongoDB
    private static readonly DateTime Now = new(2026, 12, 10, 12, 0, 0, DateTimeKind.Utc);

    private static ArticleResponseDto Article(Action<ArticleResponseDto>? change = null)
    {
        var article = new ArticleResponseDto
        {
            Id = ArticleId, Title = "Baterías para autoconsumo", Slug = "baterias-para-autoconsumo", Summary = "Resumen suficientemente largo para el artículo.",
            Status = "Borrador", AuthorId = "b1", Author = "Ana", CategoryId = "c1", SubcategoryId = "c1a", Tags = ["solar", "baterías"],
            Blocks = [new ContentParagraphBlockDto { Text = "Hola" }], CreatedById = "u1", CreatedAt = Opened, UpdatedAt = Opened
        };
        change?.Invoke(article);
        return article;
    }

    private static ArticleResponseDto Published(Action<ArticleResponseDto>? change = null) =>
        Article(a => { a.Status = "Publicado"; a.PublishedAt = Opened.AddDays(-3); change?.Invoke(a); });

    private static ArticleResponseDto InReview(Action<ArticleResponseDto>? change = null) =>
        Article(a => { a.Status = "EnRevision"; a.Origin = "Ia"; a.RequiresReview = true; change?.Invoke(a); });

    private static ArticleReview Review(
        DateTime? proposed = null, DateTime? suggested = null, bool publishOnApproval = false) =>
        new(true, true, proposed, publishOnApproval, null, null, suggested);

    private static ArticleFormPermissions Permissions(AdminRole role) => role switch
    {
        AdminRole.Autor => new(false, false, true, false, true, false),
        AdminRole.Revisor => new(false, true, false, false, false, false),
        _ => new(true, true, true, true, true, true)
    };

    private sealed class Setup
    {
        public required FormHarness<ArticleForm> Form { get; init; }
        public required CommandDouble<CreateArticleCommand, ArticleResponseDto> Create { get; init; }
        public required CommandDouble<UpdateArticleCommand, ArticleResponseDto> Update { get; init; }
        public required CommandDouble<ApproveArticleCommand, ArticleResponseDto> Approve { get; init; }
        public required ChangeStreamDouble Changes { get; init; }
        public required List<CategoryResponseDto> Categories { get; init; }
        public FakeModule Module => Form.Js.Module;
    }

    private static ArticleResponseDto Echo(ArticleDto dto, string id = ArticleId) => new()
    {
        Id = id, Title = dto.Title, Slug = dto.Slug, Summary = dto.Summary, Status = dto.Status,
        ScheduledAt = dto.ScheduledAt, Tags = dto.Tags, Featured = dto.Featured ?? false, CoverImageId = dto.CoverImageId, CoverImageUrl = dto.CoverImageUrl,
        DocumentIds = dto.DocumentIds, AuthorId = dto.AuthorId, CategoryId = dto.CategoryId, SubcategoryId = dto.SubcategoryId,
        Blocks = dto.Blocks, UpdatedAt = Later, CreatedById = "u1", PublishedAt = dto.Status == "Publicado" ? Later : null
    };

    /// <summary>Abre el formulario (nuevo si no hay <paramref name="article"/>) con el editor ya montado.</summary>
    private static async Task<Setup> OpenAsync(
        ArticleResponseDto? article = null, AdminRole role = AdminRole.Editor, ArticleReview? review = null,
        Func<UpdateArticleCommand, Result<ArticleResponseDto>>? update = null, Func<ApproveArticleCommand, Result<ArticleResponseDto>>? approve = null,
        bool created = false, BlockEditor.LocalDraft? draft = null, IReadOnlyList<DocumentResponseDto>? documents = null, string? inherited = null,
        IReadOnlyList<MediaUse>? uses = null, string creatorId = "u1", string? missingId = null, Action<IServiceCollection>? tools = null)
    {
        var categories = new List<CategoryResponseDto>
        {
            new() { Id = "c1", Name = "Solar", Order = 1 }, new() { Id = "c1a", Name = "Autoconsumo", ParentId = "c1", Order = 1 },
            new() { Id = "c2", Name = "Baterías", Order = 2 }, new() { Id = "c2a", Name = "Litio", ParentId = "c2", Order = 1 }
        };
        var authors = new List<AuthorOption> { new("b1", "Ana", true), new("b2", "Luis", true), new("b3", "Eva", false) };
        var options = new ArticleFormOptions(categories, authors, 3, Permissions(role));
        var changes = new ChangeStreamDouble();
        var images = new Dictionary<string, ImageMetadataResponseDto>
        {
            [ImageA] = Image(ImageA, "tejado.jpg", "Un tejado con paneles"), [ImageB] = Image(ImageB, "cocina.jpg", "cocina")
        };
        var stored = new[] { Document(DocA, "Guía de ayudas"), Document(DocB, "Factura tipo"), Document(DocC, "Tabla de consumos") };
        var createDouble = new CommandDouble<CreateArticleCommand, ArticleResponseDto>(c => Echo(c.Article, "a00000000000000000000099"));
        var updateDouble = new CommandDouble<UpdateArticleCommand, ArticleResponseDto>(update ?? (c => Echo(c.Article, c.Id)));
        var approveDouble = new CommandDouble<ApproveArticleCommand, ArticleResponseDto>(approve ?? (c => Article(a =>
        {
            a.Status = c.Decision switch { ApprovalDecision.Publish => "Publicado", ApprovalDecision.Schedule => "Programado", _ => "Borrador" };
            a.ScheduledAt = c.ScheduledAt; a.ReviewedBy = "ana"; a.ReviewedAt = Later; a.UpdatedAt = Later;
            a.PublishedAt = c.Decision == ApprovalDecision.Publish ? Later : null; a.CreatedById = creatorId; a.Origin = "Ia";
        })));

        var form = await FormHarness<ArticleForm>.StartAsync(services =>
        {
            AddReviewTools(services);
            tools?.Invoke(services);
            services.AddSingleton<ICurrentActor>(new FixedActor(Actor.User("u1", "ana", role)));
            services.AddSingleton<TimeProvider>(new FixedTime(Now));
            services.AddSingleton<ICmsChangeStream>(changes);
            services.AddScoped<MediaModule>();
            services.AddSingleton<ICommandHandler<CreateArticleCommand, ArticleResponseDto>>(createDouble);
            services.AddSingleton<ICommandHandler<UpdateArticleCommand, ArticleResponseDto>>(updateDouble);
            services.AddSingleton<ICommandHandler<ApproveArticleCommand, ArticleResponseDto>>(approveDouble);
            services.AddSingleton<IQueryHandler<GetArticleForEditQuery, ArticleForEdit>>(new QueryDouble<GetArticleForEditQuery, ArticleForEdit>(
                _ => article is null ? Error.NotFound("El artículo no existe.") : new ArticleForEdit(
                    article, review ?? Review(), documents ?? [], options with { Categories = categories }, article.UpdatedAt, inherited)));
            services.AddSingleton<IQueryHandler<GetArticleFormDefaultsQuery, ArticleFormDefaults>>(
                new QueryDouble<GetArticleFormDefaultsQuery, ArticleFormDefaults>(_ => new ArticleFormDefaults(
                    new ArticleDto { Status = Permissions(role).CanPublish ? "Publicado" : "Borrador" }, options)));
            services.AddSingleton(Stub<ICategoryService>.Of(("GetAllAsync", _ => categories.ToList())));
            services.AddSingleton(Stub<IImageService>.Of(("GetByIdAsync", a => images.GetValueOrDefault((string)a[0]!))));
            services.AddSingleton(Stub<IDocumentService>.Of(
                ("GetByIdsAsync", a => stored.Where(d => ((IEnumerable<string>)a[0]!).Contains(d.Id)).ToList())));
            services.AddSingleton<IQueryHandler<GetMediaUsesQuery, IReadOnlyDictionary<string, IReadOnlyList<MediaUse>>>>(
                new QueryDouble<GetMediaUsesQuery, IReadOnlyDictionary<string, IReadOnlyList<MediaUse>>>(q =>
                    Result.Success<IReadOnlyDictionary<string, IReadOnlyList<MediaUse>>>(q.Ids.ToDictionary(id => id, id => uses ?? []))));
            services.AddSingleton<IQueryHandler<SearchImagesQuery, IReadOnlyList<ImageLibraryItem>>>(
                new QueryDouble<SearchImagesQuery, IReadOnlyList<ImageLibraryItem>>(_ =>
                    Result.Success<IReadOnlyList<ImageLibraryItem>>([.. images.Values.Select(i => new ImageLibraryItem(i, [], false))])));
            services.AddSingleton<IQueryHandler<SearchDocumentsQuery, IReadOnlyList<DocumentLibraryItem>>>(
                new QueryDouble<SearchDocumentsQuery, IReadOnlyList<DocumentLibraryItem>>(_ =>
                    Result.Success<IReadOnlyList<DocumentLibraryItem>>([.. stored.Select(d => new DocumentLibraryItem(d, []))])));
        }, new() { ["Id"] = article?.Id ?? missingId, ["Created"] = created }, module =>
        {
            module.Results["readBody"] = Body;
            module.Results["findDraft"] = draft;
        });

        if (missingId is null) await form.MountedAsync();
        return new Setup { Form = form, Create = createDouble, Update = updateDouble, Approve = approveDouble, Changes = changes, Categories = categories };
    }

    private static ImageMetadataResponseDto Image(string id, string file, string alt) => new()
    {
        Id = id, OriginalFileName = file, Alt = alt, OriginalWidth = 1600, OriginalHeight = 900,
        Variants = [new ImageVariantDto { Width = 400, PublicUrl = $"/uploads/{id}-400.webp" }, new ImageVariantDto { Width = 1600, PublicUrl = $"/uploads/{id}-1600.webp" }]
    };

    private static DocumentResponseDto Document(string id, string name) =>
        new() { Id = id, DisplayName = name, OriginalFileName = $"{name}.pdf", Extension = ".pdf", SizeBytes = 2048, IsPublic = true };

    private static string[] OptionValues(Setup setup, string selector) =>
        [.. setup.Form.Html().QuerySelectorAll($"{selector} option").Select(o => o.GetAttribute("value") ?? string.Empty)];

    private static BlockEditor Editor(Setup setup) =>
        ((DotNetObjectReference<BlockEditor>)setup.Module.Of("mountForm").Single().Args[2]!).Value;

    private static string CoverSection(Setup setup) => setup.Form.Text("section[aria-labelledby=coverTitle]");

    // ── Lo que se pinta ───────────────────────────────────────────────────

    [Fact]
    public async Task Un_articulo_nuevo_enseña_sus_campos_con_etiqueta_y_marca_para_la_copia_local()
    {
        var setup = await OpenAsync();
        var html = setup.Form.Html();

        Assert.Equal("Título", html.QuerySelector("label[for=title]")!.TextContent.Trim());
        Assert.Equal("Dirección", html.QuerySelector("label[for=slug]")!.TextContent.Trim());
        Assert.Contains("/articulos/", html.QuerySelector("#slug")!.ParentElement!.TextContent);
        Assert.Equal("Resumen", html.QuerySelector("label[for=summary]")!.TextContent.Trim());
        Assert.Equal("Autor", html.QuerySelector("label[for=authorId]")!.TextContent.Trim());
        foreach (var name in new[] { "title", "slug", "summary", "authorId", "category", "subcategory", "status", "coverUrl", "coverImageId", "documentIds" })
            Assert.NotNull(html.QuerySelector($"form#articleForm [data-draft-field={name}]"));
        Assert.NotNull(html.QuerySelector("form#articleForm #contentBlocksEditor"));
        Assert.Equal("true", html.QuerySelector("#contentBlocksEditor")!.GetAttribute("data-article-blocks"));
        Assert.False(html.QuerySelector("#contentBlocksEditor")!.HasAttribute("data-article-id"));
        Assert.Equal("Guardar artículo", setup.Form.Text("#saveTop"));
        Assert.Equal("Guardar artículo", setup.Form.Text("#saveBottom"));
        Assert.Null(html.QuerySelector("a[href$='/historial']"));
        Assert.DoesNotContain("Ver página pública", html.Body!.TextContent);
        Assert.Contains("0 de 500 caracteres", setup.Form.Text("#summaryCount"));
    }

    [Fact]
    public async Task Un_articulo_guardado_enseña_sus_valores_el_historial_y_el_editor_con_su_id()
    {
        var setup = await OpenAsync(Article());
        var html = setup.Form.Html();

        Assert.Equal("Baterías para autoconsumo", html.QuerySelector("#title")!.GetAttribute("value"));
        Assert.Equal("baterias-para-autoconsumo", html.QuerySelector("#slug")!.GetAttribute("value"));
        Assert.Equal("b1", html.QuerySelector("#authorId")!.GetAttribute("value"));
        Assert.Equal($"/admin/articulos/{ArticleId}/historial", html.QuerySelector("a[href$='/historial']")!.GetAttribute("href"));
        Assert.Equal(ArticleId, html.QuerySelector("#contentBlocksEditor")!.GetAttribute("data-article-id"));
        Assert.Equal("Guardar cambios", setup.Form.Text("#saveTop"));
        Assert.Contains($"articulo:{ArticleId}:u1", System.Text.Json.JsonSerializer.Serialize(setup.Module.Of("mountForm").Single().Args[3]));
    }

    [Fact]
    public async Task Ver_pagina_publica_solo_sale_con_el_articulo_publicado()
    {
        var published = await OpenAsync(Published());
        var draft = await OpenAsync(Article());

        var link = published.Form.Html().QuerySelector("a[href='/articulos/baterias-para-autoconsumo']")!;
        Assert.Equal("_blank", link.GetAttribute("target"));
        Assert.Contains("Ver página pública", link.TextContent);
        Assert.False(draft.Form.Has("a[href='/articulos/baterias-para-autoconsumo']"));
    }

    [Fact]
    public async Task Un_articulo_que_no_se_puede_abrir_lo_dice_y_no_enseña_el_formulario()
    {
        var form = (await OpenAsync(missingId: "no-existe")).Form;

        Assert.Equal("El artículo no existe.", form.Text("[role=alert]"));
        Assert.False(form.Has("form"));
        Assert.False(form.Has("#saveTop"));
        Assert.True(form.Has("a[href='/admin/articulos']"));
    }

    [Fact]
    public async Task Al_llegar_tras_crear_el_mensaje_dice_el_estado_del_articulo()
    {
        var setup = await OpenAsync(Published(), created: true);

        Assert.Equal("Artículo guardado y publicado.", setup.Form.Text("div[role=status]"));
    }

    [Fact]
    public async Task Ni_los_botones_ni_las_ventanas_pueden_enviar_el_formulario()
    {
        var setup = await OpenAsync(Article());
        var picking = setup.Form.ClickAsync("coverPick");
        await setup.Form.UntilAsync(() => setup.Form.Has("dialog"), "se abre la biblioteca");

        var html = setup.Form.Html();
        Assert.Empty(html.QuerySelectorAll("form [type=submit]"));
        Assert.Empty(html.QuerySelectorAll("form dialog"));
        Assert.Empty(html.QuerySelectorAll("form form"));
        Assert.Empty(html.QuerySelectorAll("dialog form")); // Intro en el buscador no envía nada

        await setup.Form.ClickTextAsync("Cancelar");
        await picking;
        Assert.Empty(setup.Update.Received);
    }

    // ── Estado según el rol ───────────────────────────────────────────────

    [Theory]
    [InlineData(AdminRole.Editor, "Publicado", new[] { "Publicado", "Programado", "Borrador" })]
    [InlineData(AdminRole.Autor, "Borrador", new[] { "Borrador", "EnRevision" })]
    public async Task Un_articulo_nuevo_empieza_en_publicado_si_se_puede_publicar_y_si_no_en_borrador(AdminRole role, string current, string[] options)
    {
        var setup = await OpenAsync(role: role);

        Assert.Equal(current, setup.Form.Html().QuerySelector("#status")!.GetAttribute("value"));
        Assert.Equal(options, OptionValues(setup, "#status"));
        Assert.False(setup.Form.Has("#scheduledAt"));
    }

    [Fact]
    public async Task Una_autora_no_ve_opciones_de_publicacion_ni_el_panel_de_aprobacion()
    {
        var setup = await OpenAsync(Article(), AdminRole.Autor);
        var status = setup.Form.Html().QuerySelector("#status")!;

        Assert.DoesNotContain("Publicado", status.TextContent);
        Assert.DoesNotContain("Programado", status.TextContent);
        Assert.Contains("Enviar a revisión", status.TextContent);
        Assert.Contains("otra persona lo revisará", setup.Form.Html().Body!.TextContent);
        Assert.False(setup.Form.Has("[data-approval]"));
    }

    [Fact]
    public async Task Programado_pide_la_fecha_en_la_hora_del_portal_y_la_manda_en_utc()
    {
        var setup = await OpenAsync(Article());
        await setup.Form.ChangeAsync("status", "Programado");
        Assert.Equal("datetime-local", setup.Form.Html().QuerySelector("#scheduledAt")!.GetAttribute("type"));

        await setup.Form.ChangeAsync("scheduledAt", "2027-01-15T09:30");
        await setup.Form.ClickAsync("saveTop");

        var sent = Assert.Single(setup.Update.Received).Article;
        Assert.Equal("Programado", sent.Status);
        Assert.Equal(PortalTime.ToUtc(new DateTime(2027, 1, 15, 9, 30, 0)), sent.ScheduledAt);
    }

    [Fact]
    public async Task Un_articulo_programado_enseña_su_fecha_igual_que_la_lista_y_la_conserva_al_guardar()
    {
        var at = new DateTime(2026, 12, 20, 14, 7, 0, DateTimeKind.Utc);
        var setup = await OpenAsync(Article(a => { a.Status = "Programado"; a.ScheduledAt = at; }));

        Assert.Equal(PortalTime.ToInput(at), setup.Form.Html().QuerySelector("#scheduledAt")!.GetAttribute("value"));
        await setup.Form.ClickAsync("saveTop");

        Assert.Equal(at, Assert.Single(setup.Update.Received).Article.ScheduledAt);
        Assert.Contains($"programado para el {PortalTime.Display(at)}", setup.Form.Text("div[role=status]"));
    }

    [Fact]
    public async Task En_revision_el_estado_no_se_cambia_y_dice_quien_lo_publicara()
    {
        var approver = await OpenAsync(InReview(), AdminRole.Revisor);
        var author = await OpenAsync(InReview(), AdminRole.Autor);

        Assert.Null(approver.Form.Html().QuerySelector("select#status"));
        Assert.Contains("apruébalo arriba", approver.Form.Text("#statusReview"));
        Assert.Contains("lo publicará quien lo apruebe", author.Form.Text("#statusReview"));
        Assert.False(author.Form.Has("[data-approval]"));
    }

    [Fact]
    public async Task Guardar_un_articulo_en_revision_lo_deja_en_revision()
    {
        var setup = await OpenAsync(InReview(), AdminRole.Autor);

        await setup.Form.ClickAsync("saveTop");

        Assert.Equal("EnRevision", Assert.Single(setup.Update.Received).Article.Status);
        Assert.Contains("Queda en revisión", setup.Form.Text("div[role=status]"));
    }

    // ── Aprobación ────────────────────────────────────────────────────────

    [Fact]
    public async Task El_panel_de_aprobacion_enseña_la_propuesta_de_la_IA_y_si_la_fecha_ya_paso()
    {
        var future = await OpenAsync(InReview(), review: Review(Now.AddDays(3), Now.AddDays(3)));
        var past = await OpenAsync(InReview(), review: Review(Now.AddDays(-1), null, publishOnApproval: true));
        var immediate = await OpenAsync(InReview(), review: Review(publishOnApproval: true));

        Assert.Contains("Generado con IA", future.Form.Text("#approvalTitle"));
        Assert.Contains(PortalTime.Display(Now.AddDays(3)), future.Form.Text("#approvalProposal"));
        Assert.DoesNotContain("ya pasó", future.Form.Text("#approvalProposal"));
        Assert.Contains("esa fecha ya pasó", past.Form.Text("#approvalProposal"));
        Assert.Contains("en cuanto se aprobara", immediate.Form.Text("#approvalProposal"));
        Assert.All([future, past, immediate], s => Assert.Empty(s.Form.Html().QuerySelectorAll("[data-approval] input[type=radio][checked]"))); // decide una persona
        Assert.Equal(PortalTime.ToInput(Now.AddDays(3)), future.Form.Html().QuerySelector("#approvalScheduledAt")!.GetAttribute("value"));
    }

    [Fact]
    public async Task Sin_propuesta_la_fecha_sugerida_es_manana_a_las_9_del_portal()
    {
        var setup = await OpenAsync(InReview(a => a.Origin = "Manual"), review: Review());
        var html = setup.Form.Html();

        Assert.Empty(html.QuerySelectorAll("[data-approval] input[type=radio][checked]"));
        var value = html.QuerySelector("#approvalScheduledAt")!.GetAttribute("value");
        Assert.Equal(PortalTime.TomorrowAt(9, Now).ToString("yyyy-MM-ddTHH:mm", CultureInfo.InvariantCulture), value);
        Assert.EndsWith("T09:00", value); // las 9:00 se ven como las 9:00
    }

    [Fact]
    public async Task Sin_elegir_nada_no_se_aprueba_y_se_pide_la_decision()
    {
        var setup = await OpenAsync(InReview(), review: Review(publishOnApproval: true));

        await setup.Form.ClickAsync("approve");

        Assert.Empty(setup.Approve.Received);
        Assert.Contains("Elige qué hacer con el artículo", setup.Form.Text("[data-approval]"));
    }

    [Fact]
    public async Task Escribir_la_fecha_elige_programar()
    {
        var setup = await OpenAsync(InReview());

        await setup.Form.ChangeAsync("approvalScheduledAt", "2026-12-24T10:15");
        Assert.True(setup.Form.Html().QuerySelector("#decisionSchedule")!.HasAttribute("checked"));
        await setup.Form.ClickAsync("approve");

        Assert.Equal(ApprovalDecision.Schedule, Assert.Single(setup.Approve.Received).Decision);
    }

    [Fact]
    public async Task Guardar_con_el_foco_en_la_fecha_sin_cambiarla_no_cambia_la_decision()
    {
        var setup = await OpenAsync(InReview());
        await setup.Form.ChangeAsync("decisionPublish", "on");

        // Ctrl+S avisa del campo con el foco aunque no se haya escrito nada.
        await setup.Form.ChangeAsync("approvalScheduledAt", setup.Form.Html().QuerySelector("#approvalScheduledAt")!.GetAttribute("value")!);

        Assert.True(setup.Form.Html().QuerySelector("#decisionPublish")!.HasAttribute("checked"));
    }

    [Fact]
    public async Task Aprobar_como_borrador_manda_la_decision_con_la_version_y_el_formulario_refleja_el_estado_nuevo()
    {
        var setup = await OpenAsync(InReview(), AdminRole.Editor);
        await setup.Form.ChangeAsync("decisionKeep", "on");

        await setup.Form.ClickAsync("approve");

        var sent = Assert.Single(setup.Approve.Received);
        Assert.Equal((ArticleId, ApprovalDecision.KeepDraft, null, Opened), (sent.Id, sent.Decision, sent.ScheduledAt, sent.ExpectedUpdatedAt));
        Assert.Equal("Artículo aprobado. Queda como borrador revisado.", setup.Form.Text("div[role=status]"));
        Assert.False(setup.Form.Has("[data-approval]"));
        Assert.Equal("Borrador", setup.Form.Html().QuerySelector("select#status")!.GetAttribute("value")); // ya se puede publicar o programar
        Assert.Contains("revisado por ana", setup.Form.Text("#reviewedLine"));

        await setup.Form.ClickAsync("saveTop");
        Assert.Equal(Later, Assert.Single(setup.Update.Received).ExpectedUpdatedAt); // la marca de versión es la nueva
    }

    [Fact]
    public async Task Aprobar_y_publicar_o_programar_manda_la_decision_elegida()
    {
        var publish = await OpenAsync(InReview());
        await publish.Form.ChangeAsync("decisionPublish", "on");
        await publish.Form.ClickAsync("approve");

        var schedule = await OpenAsync(InReview());
        await schedule.Form.ChangeAsync("decisionSchedule", "on");
        await schedule.Form.ChangeAsync("approvalScheduledAt", "2026-12-24T10:15");
        await schedule.Form.ClickAsync("approve");

        Assert.Equal(ApprovalDecision.Publish, Assert.Single(publish.Approve.Received).Decision);
        Assert.Equal("Artículo aprobado y publicado.", publish.Form.Text("div[role=status]"));
        Assert.Equal("Publicado", publish.Form.Html().QuerySelector("select#status")!.GetAttribute("value"));
        var scheduled = Assert.Single(schedule.Approve.Received);
        Assert.Equal((ApprovalDecision.Schedule, PortalTime.ToUtc(new DateTime(2026, 12, 24, 10, 15, 0))), (scheduled.Decision, scheduled.ScheduledAt));
        Assert.Contains("aprobado y programado para el", schedule.Form.Text("div[role=status]"));
    }

    [Fact]
    public async Task Programar_sin_fecha_no_aprueba_y_lo_dice_junto_a_la_fecha()
    {
        var setup = await OpenAsync(InReview());
        await setup.Form.ChangeAsync("decisionSchedule", "on");
        await setup.Form.ChangeAsync("approvalScheduledAt", "");

        await setup.Form.ClickAsync("approve");

        Assert.Empty(setup.Approve.Received);
        Assert.Equal("Indica la fecha y hora de publicación.", setup.Form.Text("#approvalScheduledAt-error"));
        Assert.Equal("true", setup.Form.Html().QuerySelector("#approvalScheduledAt")!.GetAttribute("aria-invalid"));
    }

    [Fact]
    public async Task Con_cambios_sin_guardar_aprobar_avisa_y_guarda_primero()
    {
        var setup = await OpenAsync(InReview());
        await setup.Form.ChangeAsync("decisionKeep", "on");
        await setup.Form.RunAsync(() => Editor(setup).HandleDirtyChanged(true));
        Assert.Equal("Guardar y aprobar", setup.Form.Text("#approve"));
        Assert.Contains("se guardan primero", setup.Form.Text("#approvalDirty"));

        await setup.Form.ClickAsync("approve");

        Assert.Single(setup.Update.Received);
        var approved = Assert.Single(setup.Approve.Received);
        Assert.Equal(Later, approved.ExpectedUpdatedAt); // aprueba lo que acaba de guardar
    }

    [Fact]
    public async Task Si_guardar_falla_no_se_aprueba()
    {
        var setup = await OpenAsync(InReview(), update: _ => Error.Validation("El resumen debe tener entre 20 y 500 caracteres.", "Summary"));
        await setup.Form.ChangeAsync("decisionPublish", "on");
        await setup.Form.ChangeAsync("summary", "corto");
        await setup.Form.RunAsync(() => Editor(setup).HandleDirtyChanged(true));

        await setup.Form.ClickAsync("approve");

        Assert.Empty(setup.Approve.Received);
        Assert.Equal("El resumen debe tener entre 20 y 500 caracteres.", setup.Form.Text("#summary-error"));
        Assert.True(setup.Form.Has("[data-approval]"));
    }

    [Fact]
    public async Task Si_el_articulo_cambio_antes_de_aprobar_se_avisa_y_aprobar_de_todas_formas_guarda_lo_que_se_ve_y_aprueba_eso()
    {
        var calls = 0;
        var setup = await OpenAsync(InReview(), approve: c => ++calls == 1
            ? Error.Conflict("Alguien ha guardado este artículo después de que lo abrieras.", UpdateArticleCommand.StaleField)
            : Article(a => { a.Status = "Borrador"; a.UpdatedAt = Later; }));
        await setup.Form.ChangeAsync("decisionPublish", "on");

        await setup.Form.ClickAsync("approve");
        var notice = setup.Form.Html().QuerySelector("[data-concurrent-edit]")!;
        Assert.Contains("no se ha aprobado", notice.TextContent);
        await setup.Form.UntilAsync(() => setup.Module.Of("focusField").Any(c => c.Args[0] is "concurrentEdit"), "el foco va al aviso");
        Assert.Equal($"/admin/articulos/editar/{ArticleId}", notice.QuerySelector("a")!.GetAttribute("href"));

        Assert.Empty(setup.Update.Received);

        await setup.Form.ChangeAsync("decisionKeep", "on"); // la persona cambia de idea al ver el aviso
        await setup.Form.ClickTextAsync("Aprobar de todas formas");

        // Sin cambios propios también se guarda: si no, se aprobaría un texto que no está en esta pantalla.
        var saved = Assert.Single(setup.Update.Received);
        Assert.Equal(("Baterías para autoconsumo", null), (saved.Article.Title, saved.ExpectedUpdatedAt));
        Assert.Equal([(ApprovalDecision.Publish, Opened), (ApprovalDecision.KeepDraft, Later)],
            setup.Approve.Received.Select(c => (c.Decision!.Value, c.ExpectedUpdatedAt!.Value)));
        Assert.False(setup.Form.Has("[data-concurrent-edit]"));
    }

    [Fact]
    public async Task Si_otra_persona_ya_lo_aprobo_aprobar_de_todas_formas_no_guarda_ni_aprueba_y_lo_dice()
    {
        var article = InReview();
        var setup = await OpenAsync(article, approve: _ => Error.Conflict("Ya no está en revisión.", UpdateArticleCommand.StaleField));
        await setup.Form.ChangeAsync("decisionKeep", "on");
        await setup.Form.ClickAsync("approve");
        (article.Status, article.PublishedAt) = ("Publicado", Later);

        await setup.Form.ClickTextAsync("Aprobar de todas formas");

        Assert.Empty(setup.Update.Received);
        Assert.Single(setup.Approve.Received);
        Assert.Contains("Otra persona ya revisó este artículo", setup.Form.Text("#formMessage"));
        Assert.Equal("Publicado", setup.Form.Html().QuerySelector("select#status")!.GetAttribute("value"));
    }

    [Fact]
    public async Task Quien_aprueba_y_ya_no_puede_editar_el_articulo_ve_el_resultado_y_un_enlace_a_la_lista()
    {
        var setup = await OpenAsync(InReview(), AdminRole.Revisor, creatorId: "otra-persona");
        await setup.Form.ChangeAsync("decisionPublish", "on");

        await setup.Form.ClickAsync("approve");

        Assert.Equal("Artículo aprobado y publicado.", setup.Form.Text("div[role=status]"));
        Assert.False(setup.Form.Has("form"));
        Assert.Contains("Ya no puedes editar este artículo", setup.Form.Html().Body!.TextContent);
        Assert.True(setup.Form.Has("a[href='/admin/articulos']"));
    }

    // ── Campos ────────────────────────────────────────────────────────────

    [Fact]
    public async Task El_autor_desactivado_que_ya_firmaba_sigue_en_la_lista_marcado()
    {
        var setup = await OpenAsync(Article(a => a.AuthorId = "b3"));

        Assert.Equal("Eva (desactivado)", setup.Form.Html().QuerySelector("#authorId option[value=b3]")!.TextContent);
        Assert.Equal("b3", setup.Form.Html().QuerySelector("#authorId")!.GetAttribute("value"));
    }

    [Fact]
    public async Task Sin_autor_elegido_no_se_guarda_y_el_error_sale_junto_al_campo()
    {
        var setup = await OpenAsync();
        await setup.Form.ChangeAsync("title", "Un titular con autor ausente");

        await setup.Form.ClickAsync("saveTop");

        Assert.Empty(setup.Create.Received);
        Assert.Equal("Elige quién firma el artículo.", setup.Form.Text("#authorId-error"));
        Assert.Equal("authorId-error", setup.Form.Html().QuerySelector("#authorId")!.GetAttribute("aria-describedby"));
        Assert.Contains("Blazor._internal.domWrapper.focus", setup.Form.Js.RuntimeCalls);
    }

    [Fact]
    public async Task La_subcategoria_depende_de_la_categoria_y_se_reinicia_al_cambiarla()
    {
        var setup = await OpenAsync(Article());
        Assert.Equal(["", "c1a"], OptionValues(setup, "#subcategory"));
        Assert.Equal("c1a", setup.Form.Html().QuerySelector("#subcategory")!.GetAttribute("value"));

        await setup.Form.ChangeAsync("category", "c2");
        Assert.Equal(["", "c2a"], OptionValues(setup, "#subcategory"));
        Assert.Null(setup.Form.Html().QuerySelector("#subcategory")!.GetAttribute("value"));

        await setup.Form.ChangeAsync("category", "");
        Assert.True(setup.Form.Html().QuerySelector("#subcategory")!.HasAttribute("disabled"));
        await setup.Form.ClickAsync("saveTop");
        var sent = Assert.Single(setup.Update.Received).Article;
        Assert.Null(sent.CategoryId);
        Assert.Null(sent.SubcategoryId);
    }

    [Fact]
    public async Task Una_subcategoria_guardada_como_categoria_se_pone_donde_va()
    {
        var setup = await OpenAsync(Article(a => { a.CategoryId = "c2a"; a.SubcategoryId = null; }));

        Assert.Equal("c2", setup.Form.Html().QuerySelector("#category")!.GetAttribute("value"));
        Assert.Equal("c2a", setup.Form.Html().QuerySelector("#subcategory")!.GetAttribute("value"));
    }

    [Fact]
    public async Task La_lista_de_categorias_se_actualiza_con_el_aviso_de_cambios_y_conserva_lo_elegido()
    {
        var setup = await OpenAsync(Article());
        setup.Categories.Add(new CategoryResponseDto { Id = "c3", Name = "Aerotermia", Order = 3 });
        setup.Categories.Add(new CategoryResponseDto { Id = "c1b", Name = "Aislada", ParentId = "c1", Order = 2 });

        setup.Changes.Push(CmsModule.Categories);

        await setup.Form.UntilAsync(() => setup.Form.Has("#category option[value=c3]"), "llega la categoría nueva");
        Assert.Equal(["", "c1a", "c1b"], OptionValues(setup, "#subcategory"));
        Assert.Equal("c1", setup.Form.Html().QuerySelector("#category")!.GetAttribute("value"));
        Assert.Equal("c1a", setup.Form.Html().QuerySelector("#subcategory")!.GetAttribute("value"));

        setup.Categories.RemoveAll(c => c.Id == "c1a");
        setup.Changes.Push(CmsModule.Categories);
        await setup.Form.UntilAsync(() => !setup.Form.Has("#subcategory option[value=c1a]"), "se va la subcategoría borrada");
        Assert.Null(setup.Form.Html().QuerySelector("#subcategory")!.GetAttribute("value"));
        Assert.Equal("c1", setup.Form.Html().QuerySelector("#category")!.GetAttribute("value")); // la categoría sigue existiendo
        await setup.Form.UntilAsync(() => setup.Module.Of("fieldsChanged").Any(), "cuenta como cambio sin guardar");

        await setup.Form.ClickAsync("saveTop");
        var sent = Assert.Single(setup.Update.Received).Article;
        Assert.Equal(("c1", null), (sent.CategoryId, sent.SubcategoryId));
    }

    [Theory]
    [InlineData(AdminRole.Editor, true)]
    [InlineData(AdminRole.Autor, false)]
    public async Task Gestionar_categorias_solo_sale_con_permiso_y_se_abre_en_otra_pestaña(AdminRole role, bool visible)
    {
        var setup = await OpenAsync(Article(), role);

        var link = setup.Form.Html().QuerySelector("a[href='/admin/categorias']");
        Assert.Equal(visible, link is not null);
        if (visible) Assert.Equal("_blank", link!.GetAttribute("target"));
    }

    [Fact]
    public async Task El_titulo_es_una_sola_linea_y_la_direccion_sigue_al_titulo_solo_si_nunca_se_publico()
    {
        var created = await OpenAsync();
        var draft = await OpenAsync(Article(a => a.Slug = "escrita-a-mano"));
        var published = await OpenAsync(Published());

        await created.Form.ChangeAsync("title", "Cuánto cuesta\r\nuna batería");
        await draft.Form.ChangeAsync("title", "Otro título");
        await published.Form.ChangeAsync("title", "Un título corregido");

        Assert.Equal("Cuánto cuesta una batería", created.Form.Html().QuerySelector("#title")!.GetAttribute("value"));
        Assert.Equal("cuanto-cuesta-una-bateria", created.Form.Html().QuerySelector("#slug")!.GetAttribute("value"));
        Assert.Equal("escrita-a-mano", draft.Form.Html().QuerySelector("#slug")!.GetAttribute("value"));
        Assert.Equal("baterias-para-autoconsumo", published.Form.Html().QuerySelector("#slug")!.GetAttribute("value"));
        Assert.Contains("redirige a la nueva", published.Form.Html().Body!.TextContent);
    }

    [Fact]
    public async Task El_resumen_cuenta_sus_caracteres_con_los_limites()
    {
        var setup = await OpenAsync(Article());

        Assert.Equal($"{Article().Summary.Length} de 500 caracteres (mínimo 20).", setup.Form.Text("#summaryCount"));
        await setup.Form.ChangeAsync("summary", "corto");
        Assert.Contains("5 de 500", setup.Form.Text("#summaryCount"));
        Assert.Contains("text-amber-800", setup.Form.Html().QuerySelector("#summaryCount")!.ClassName);
    }

    [Fact]
    public async Task El_destacado_se_conserva_con_su_caja_informativa()
    {
        var active = await OpenAsync(Published(a => a.Featured = true));
        var waiting = await OpenAsync(Article(a => a.Featured = true));
        var none = await OpenAsync(Article());

        Assert.Contains("Activo en portada", active.Form.Text("[data-featured]"));
        Assert.Contains("En espera", waiting.Form.Text("[data-featured]"));
        Assert.NotNull(active.Form.Html().QuerySelector("[data-featured] a[href='/'][target=_blank]"));
        Assert.False(none.Form.Has("[data-featured]"));

        await waiting.Form.ClickAsync("saveTop");
        Assert.Null(Assert.Single(waiting.Update.Received).Article.Featured); // sin valor, el caso de uso conserva el que haya ahora
    }

    // ── Guardar ───────────────────────────────────────────────────────────

    [Fact]
    public async Task Guardar_envia_todo_lo_escrito_y_lo_que_no_se_ve_con_la_version_abierta_y_no_sale_del_formulario()
    {
        var setup = await OpenAsync(
            Article(a => { a.Slug = "escrita-a-mano"; a.DocumentIds = [DocA]; a.CoverImageUrl = "https://fuera.example/portada.jpg"; }), documents: [Document(DocA, "Guía de ayudas")]);
        await setup.Form.ChangeAsync("title", "Un titular corregido");
        await setup.Form.ChangeAsync("summary", "Un resumen corregido, igual de largo que el anterior.");
        await setup.Form.ChangeAsync("authorId", "b2");

        await setup.Form.ClickAsync("saveTop");

        var sent = Assert.Single(setup.Update.Received);
        Assert.Equal((ArticleId, Opened), (sent.Id, sent.ExpectedUpdatedAt));
        var dto = sent.Article;
        Assert.Equal(("Un titular corregido", "escrita-a-mano", "Un resumen corregido, igual de largo que el anterior."),
            (dto.Title, dto.Slug, dto.Summary));
        Assert.Equal(("b2", "Luis", "c1", "c1a"), (dto.AuthorId, dto.Author, dto.CategoryId, dto.SubcategoryId));
        Assert.Equal(["solar", "baterías"], dto.Tags);
        Assert.Equal(("Borrador", null, "https://fuera.example/portada.jpg"), (dto.Status, dto.CoverImageId, dto.CoverImageUrl));
        Assert.Equal([DocA], dto.DocumentIds);
        Assert.Equal("Hola", Assert.IsType<ContentParagraphBlockDto>(Assert.Single(dto.Blocks)).Text);
        Assert.Equal("Artículo actualizado como borrador.", setup.Form.Text("div[role=status]"));
        Assert.Empty(setup.Form.Navigation.Visits);
        Assert.Equal(Opened.AddMinutes(5).ToString("yyyy-MM-ddTHH:mm:ss.fffZ", CultureInfo.InvariantCulture), setup.Module.Of("markSaved").First().Args[0]); // como lo leerá de MongoDB

        await setup.Form.ClickAsync("saveBottom");
        Assert.Equal([Opened, Later], setup.Update.Received.Select(c => c.ExpectedUpdatedAt!.Value));
    }

    [Theory]
    [InlineData("Borrador", "Publicado", "Artículo actualizado y publicado.")]
    [InlineData("Publicado", "Borrador", "Artículo actualizado como borrador.")]
    public async Task El_mensaje_de_guardado_dice_el_estado(string from, string to, string message)
    {
        var setup = await OpenAsync(from == "Publicado" ? Published() : Article());
        await setup.Form.ChangeAsync("status", to);

        await setup.Form.ClickAsync("saveTop");

        Assert.Equal(message, setup.Form.Text("div[role=status]"));
    }

    [Fact]
    public async Task Guardar_un_articulo_nuevo_pasa_a_su_direccion_de_edicion_despues_de_dar_todo_por_guardado()
    {
        var setup = await OpenAsync();
        await setup.Form.ChangeAsync("title", "Un titular nuevo");
        await setup.Form.ChangeAsync("summary", "Un resumen nuevo, suficientemente largo para guardar.");
        await setup.Form.ChangeAsync("authorId", "b1");

        await setup.Form.ClickAsync("saveBottom");

        var sent = Assert.Single(setup.Create.Received).Article;
        Assert.Equal(("un-titular-nuevo", "Publicado", "Ana"), (sent.Slug, sent.Status, sent.Author));
        var visit = Assert.Single(setup.Form.Navigation.Visits);
        Assert.Equal("/admin/articulos/editar/a00000000000000000000099?creada=true", visit.Uri);
        Assert.True(visit.ForceLoad);
        Assert.Contains("markSaved", visit.ModuleCalls); // si no, saltaría el aviso del navegador al irse
        Assert.Equal("articulo:a00000000000000000000099:u1", setup.Module.Of("markSaved").Single().Args[1]); // lo escrito mientras se creaba
    }

    [Theory]
    [InlineData("Title", "title", "El título debe tener entre 5 y 250 caracteres.")]
    [InlineData("Slug", "slug", "El slug 'x' ya está en uso.")]
    [InlineData("Summary", "summary", "El resumen es obligatorio.")]
    [InlineData("Status", "status", "Aprueba el artículo antes de publicarlo.")]
    public async Task Un_error_por_campo_sale_junto_a_su_campo_y_lleva_el_foco(string field, string control, string error)
    {
        var setup = await OpenAsync(Article(), update: _ => Error.Validation(error, field));

        await setup.Form.ClickAsync("saveTop");

        var html = setup.Form.Html();
        Assert.Equal(error, html.QuerySelector($"#{control}-error")!.TextContent.Trim());
        Assert.Equal("alert", html.QuerySelector($"#{control}-error")!.GetAttribute("role"));
        Assert.Equal($"{control}-error", html.QuerySelector($"#{control}")!.GetAttribute("aria-describedby"));
        Assert.Contains("Blazor._internal.domWrapper.focus", setup.Form.Js.RuntimeCalls);
        Assert.Empty(setup.Module.Of("markSaved"));
    }

    [Fact]
    public async Task Un_error_sin_campo_lleva_el_foco_al_aviso_y_un_exito_flota_a_la_vista()
    {
        var calls = 0;
        var setup = await OpenAsync(Article(), update: c => ++calls == 1 ? Error.Failure("No se pudo guardar.") : Echo(c.Article));

        await setup.Form.ClickAsync("saveBottom");

        var alert = setup.Form.Html().QuerySelector("#formMessage")!;
        Assert.Equal(("alert", "No se pudo guardar."), (alert.GetAttribute("role"), alert.TextContent.Trim()));
        Assert.DoesNotContain("fixed", alert.ClassList);
        await setup.Form.UntilAsync(() => setup.Module.Of("focusField").Any(c => c.Args[0] is "formMessage"), "el foco va al aviso");

        await setup.Form.ClickAsync("saveBottom");

        var status = setup.Form.Html().QuerySelector("#formMessage")!;
        Assert.Equal("status", status.GetAttribute("role"));
        Assert.Contains("fixed", status.ClassList); // se guarda con Ctrl+S desde cualquier altura
        Assert.Single(setup.Module.Of("focusField")); // al guardar bien, el foco se queda donde estaba
    }

    [Fact]
    public async Task Un_error_de_los_adjuntos_sale_en_su_seccion()
    {
        var setup = await OpenAsync(Article(), update: _ => Error.Validation("El artículo no puede tener más de 3 documentos adjuntos.", "DocumentIds"));

        await setup.Form.ClickAsync("saveTop");

        Assert.Equal("El artículo no puede tener más de 3 documentos adjuntos.", setup.Form.Text("#documentIds-error"));
    }

    [Fact]
    public async Task Un_error_de_la_fecha_programada_sale_junto_a_la_fecha()
    {
        var setup = await OpenAsync(Article(a => { a.Status = "Programado"; a.ScheduledAt = Opened.AddDays(30); }),
            update: _ => Error.Validation("La fecha de publicación programada debe ser futura.", "ScheduledAt"));

        await setup.Form.ClickAsync("saveTop");

        Assert.Equal("La fecha de publicación programada debe ser futura.", setup.Form.Text("#scheduledAt-error"));
        Assert.Equal("scheduledAt-error", setup.Form.Html().QuerySelector("#scheduledAt")!.GetAttribute("aria-describedby"));
    }

    [Fact]
    public async Task Un_error_del_destacado_sale_en_su_caja()
    {
        var setup = await OpenAsync(Article(a => a.Featured = true), update: _ => Error.Validation("El artículo debe contar con una imagen.", "Featured"));

        await setup.Form.ClickAsync("saveTop");

        Assert.Equal("El artículo debe contar con una imagen.", setup.Form.Text("[data-featured] [role=alert]"));
    }

    [Fact]
    public async Task Un_error_del_cuerpo_marca_el_bloque_y_lleva_hasta_el()
    {
        var setup = await OpenAsync(Article(), update: _ => Error.Validation("Bloque 2: La imagen necesita un texto alternativo.", "Blocks"));
        setup.Module.Results["focusBlock"] = true;

        await setup.Form.ClickAsync("saveTop");

        var issue = Assert.IsAssignableFrom<IEnumerable<ArticleValidationIssue>>(setup.Module.Of("markIssues").Single().Args[0]).Single();
        Assert.Equal([1], issue.BlockIndexes);
        Assert.Equal(1, setup.Module.Of("focusBlock").Single().Args[0]);
        Assert.Contains("Bloque 2:", setup.Form.Text("#blocks-error"));
    }

    [Fact]
    public async Task Si_otra_persona_guardo_antes_se_avisa_y_guardar_encima_no_comprueba_la_version()
    {
        var calls = 0;
        var setup = await OpenAsync(Article(), update: c => ++calls == 1
            ? Error.Conflict("Alguien ha guardado este artículo después de que lo abrieras.", UpdateArticleCommand.StaleField)
            : Echo(c.Article));

        await setup.Form.ClickAsync("saveTop");
        Assert.Contains("no se ha guardado", setup.Form.Text("[data-concurrent-edit]"));
        Assert.Single(setup.Form.Html().QuerySelectorAll("[role=alert]"), a => a.TextContent.Contains("guardado")); // un solo aviso, no dos
        await setup.Form.UntilAsync(() => setup.Module.Of("focusField").Any(c => c.Args[0] is "concurrentEdit"), "el foco va al aviso");
        Assert.Empty(setup.Module.Of("markSaved"));

        await setup.Form.ClickTextAsync("Guardar encima");

        Assert.Equal(new DateTime?[] { Opened, null }, setup.Update.Received.Select(c => c.ExpectedUpdatedAt));
        Assert.False(setup.Form.Has("[data-concurrent-edit]"));
    }

    [Fact]
    public async Task Guardar_encima_no_despublica_lo_que_otra_persona_publico_y_conserva_sus_etiquetas()
    {
        var article = Article();
        var calls = 0;
        var setup = await OpenAsync(article, update: c => ++calls == 1
            ? Error.Conflict("Alguien ha guardado este artículo después de que lo abrieras.", UpdateArticleCommand.StaleField)
            : Echo(c.Article));
        await setup.Form.ChangeAsync("title", "Mi titular, escrito a la vez");
        await setup.Form.ClickAsync("saveTop");
        (article.Status, article.PublishedAt, article.Tags, article.Title) = ("Publicado", Later, ["nueva"], "El titular de la otra persona");

        await setup.Form.ClickTextAsync("Guardar encima");

        var sent = setup.Update.Received[^1].Article;
        Assert.Equal(("Mi titular, escrito a la vez", "Publicado"), (sent.Title, sent.Status));
        Assert.Equal(["nueva"], sent.Tags);
        Assert.Equal("Artículo actualizado y publicado.", setup.Form.Text("div[role=status]"));
    }

    [Fact]
    public async Task Guardar_encima_respeta_el_estado_elegido_a_proposito()
    {
        var article = Article();
        var calls = 0;
        var setup = await OpenAsync(article, update: c => ++calls == 1
            ? Error.Conflict("Alguien ha guardado este artículo después de que lo abrieras.", UpdateArticleCommand.StaleField)
            : Echo(c.Article));
        await setup.Form.ChangeAsync("status", "Publicado");
        await setup.Form.ClickAsync("saveTop");

        await setup.Form.ClickTextAsync("Guardar encima");

        Assert.Equal("Publicado", setup.Update.Received[^1].Article.Status);
    }

    [Fact]
    public async Task Un_segundo_Ctrl_S_mientras_se_guarda_no_hace_nada_ni_mueve_el_foco()
    {
        var setup = await OpenAsync(Article(), created: true);
        setup.Update.Gate = new(TaskCreationOptions.RunContinuationsAsynchronously);

        var saving = setup.Form.ClickAsync("saveTop");
        await setup.Form.UntilAsync(() => setup.Update.Received.Count == 1, "empieza a guardar");
        await setup.Form.RunAsync(() => Editor(setup).HandleSaveRequested());

        Assert.Empty(setup.Module.Of("focusField")); // el cursor sigue donde se escribe
        setup.Update.Gate.SetResult();
        await saving;
        Assert.Single(setup.Update.Received);
    }

    [Fact]
    public async Task Cambiar_la_categoria_avisa_al_editor_de_que_cambian_los_campos()
    {
        var setup = await OpenAsync(Article(a => { a.CategoryId = "c1"; a.SubcategoryId = "c1a"; }));
        var before = setup.Module.Of("fieldsChanged").Count();

        // La subcategoría se vacía sin que la persona la toque: el editor tiene que saber que ya no es la guardada.
        await setup.Form.ChangeAsync("category", "c2");

        await setup.Form.UntilAsync(() => setup.Module.Of("fieldsChanged").Count() > before, "avisa de los campos que cambian");
    }

    [Fact]
    public async Task Lo_que_se_cambia_mientras_se_guarda_se_queda_en_pantalla_sin_guardar()
    {
        var setup = await OpenAsync(Article(a => { a.CoverImageUrl = "https://fuera.example/portada.jpg"; a.DocumentIds = [DocA]; }),
            documents: [Document(DocA, "Guía de ayudas")]);
        setup.Update.Gate = new(TaskCreationOptions.RunContinuationsAsynchronously);
        setup.Module.Results["markSaved"] = true; // el editor dice que se siguió escribiendo

        var saving = setup.Form.ClickAsync("saveTop");
        await setup.Form.UntilAsync(() => setup.Update.Received.Count == 1, "empieza a guardar");
        await setup.Form.ChangeAsync("coverUrl", "");
        await setup.Form.ChangeAsync("status", "Publicado");
        setup.Module.Results["settle"] = true;
        setup.Update.Gate.SetResult();
        await saving;

        var html = setup.Form.Html();
        Assert.Equal(string.Empty, html.QuerySelector("#coverUrl")!.GetAttribute("value") ?? string.Empty);
        Assert.Equal("Publicado", html.QuerySelector("select#status")!.GetAttribute("value"));
        Assert.Equal("Cambios sin guardar", setup.Form.Text("header [role=status]"));
        setup.Update.Gate = null;
        await setup.Form.ClickAsync("saveTop");
        Assert.Equal((null, "Publicado"), (setup.Update.Received[1].Article.CoverImageUrl, setup.Update.Received[1].Article.Status));
    }

    [Fact]
    public async Task Quitar_el_bloque_de_un_documento_quita_el_documento_y_un_adjunto_se_queda()
    {
        var setup = await OpenAsync(Article(a =>
        {
            a.Blocks = [new ContentParagraphBlockDto { Text = "Hola" }, new ContentDocumentBlockDto { DocumentId = DocA }];
            a.DocumentIds = [DocA, DocB];
        }), documents: [Document(DocA, "Guía de ayudas"), Document(DocB, "Factura tipo")]);

        await setup.Form.ClickAsync("saveTop"); // el cuerpo que se lee ya no trae el bloque del documento

        Assert.Equal([DocB], Assert.Single(setup.Update.Received).Article.DocumentIds);
        Assert.Contains("«Guía de ayudas» ya no está en el cuerpo y deja de estar adjunto", setup.Form.Text("div[role=status]"));
    }

    [Fact]
    public async Task Elegir_a_mano_un_documento_cuyo_bloque_se_quito_lo_deja_adjunto()
    {
        var setup = await OpenAsync(Article(a =>
        {
            a.Blocks = [new ContentParagraphBlockDto { Text = "Hola" }, new ContentDocumentBlockDto { DocumentId = DocA }];
            a.DocumentIds = [DocA];
        }), documents: [Document(DocA, "Guía de ayudas")]);

        var picking = setup.Form.ClickAsync("addDocuments");
        await setup.Form.UntilAsync(() => setup.Form.Has($"#pickerDocument-{DocA}"), "se abre la biblioteca");
        Assert.False(setup.Form.Html().QuerySelector($"#pickerDocument-{DocA}")!.HasAttribute("checked")); // el del cuerpo no viene marcado
        await setup.Form.CheckAsync($"pickerDocument-{DocA}", true);
        await setup.Form.ClickTextAsync("Usar la selección");
        await picking;
        await setup.Form.ClickAsync("saveTop"); // el cuerpo que se lee ya no trae el bloque

        Assert.Equal([DocA], Assert.Single(setup.Update.Received).Article.DocumentIds);
        Assert.DoesNotContain("ya no está en el cuerpo", setup.Form.Text("div[role=status]"));
    }

    [Fact]
    public async Task Un_adjunto_que_ademas_se_pone_en_el_cuerpo_se_queda_al_quitar_el_bloque()
    {
        var setup = await OpenAsync(Article(a => a.DocumentIds = [DocA]), documents: [Document(DocA, "Guía de ayudas")]);

        setup.Module.Results["readBody"] = Application.Serialization.ContentBlockJson.Serialize(
            [new ContentParagraphBlockDto { Text = "Hola" }, new ContentDocumentBlockDto { DocumentId = DocA, Title = "Guía" }]);
        await setup.Form.ClickAsync("saveTop");
        setup.Module.Results["readBody"] = Body;
        await setup.Form.ClickAsync("saveTop");

        Assert.Equal([DocA], setup.Update.Received[1].Article.DocumentIds);
    }

    [Fact]
    public async Task Un_cuerpo_demasiado_grande_dice_cuanto_ocupa_y_no_llega_a_guardarse()
    {
        var setup = await OpenAsync(Article());
        setup.Module.Results["readBody"] = new string(' ', 600 * 1024);

        await setup.Form.ClickAsync("saveTop");

        Assert.Empty(setup.Update.Received);
        Assert.Contains("El cuerpo ocupa 600 KB y el máximo son 512 KB", setup.Form.Text("#blocks-error"));
    }

    // ── Copia local ───────────────────────────────────────────────────────

    [Theory]
    [InlineData("Borrador", true)]
    [InlineData("EnRevision", false)]
    public async Task La_copia_local_no_devuelve_el_estado_si_el_articulo_cambio_despues_o_esta_en_revision(string status, bool serverChanged)
    {
        var draft = new BlockEditor.LocalDraft(new() { ["title"] = "Título de la copia", ["status"] = "Publicado" }, Opened.AddHours(1), serverChanged);
        var setup = await OpenAsync(Article(a => a.Status = status), draft: draft);

        await setup.Form.ClickTextAsync("Recuperar");
        await setup.Form.ClickAsync("saveTop");

        var sent = Assert.Single(setup.Update.Received).Article;
        Assert.Equal(("Título de la copia", status), (sent.Title, sent.Status));
    }

    [Fact]
    public async Task Recuperar_la_copia_local_pone_cada_campo_en_su_sitio()
    {
        var draft = new BlockEditor.LocalDraft(new()
        {
            ["title"] = "Título de la copia", ["slug"] = "slug-de-la-copia", ["summary"] = "Resumen de la copia, suficientemente largo.",
            ["authorId"] = "b2", ["category"] = "c2", ["subcategory"] = "c2a", ["status"] = "Borrador", ["coverUrl"] = "https://fuera.example/c.jpg",
            ["coverImageId"] = "", ["documentIds"] = $"{DocB},{DocC},no-es-un-id"
        }, Opened.AddHours(1), false);
        var setup = await OpenAsync(Article(), draft: draft);
        Assert.NotNull(setup.Form.Html().QuerySelector("[data-local-draft]"));

        await setup.Form.ClickTextAsync("Recuperar");

        var html = setup.Form.Html();
        Assert.Equal("Título de la copia", html.QuerySelector("#title")!.GetAttribute("value"));
        Assert.Equal("slug-de-la-copia", html.QuerySelector("#slug")!.GetAttribute("value"));
        Assert.Equal("b2", html.QuerySelector("#authorId")!.GetAttribute("value"));
        Assert.Equal(("c2", "c2a"), (html.QuerySelector("#category")!.GetAttribute("value"), html.QuerySelector("#subcategory")!.GetAttribute("value")));
        Assert.Equal("https://fuera.example/c.jpg", html.QuerySelector("#coverUrl")!.GetAttribute("value"));
        Assert.Equal($"{DocB},{DocC}", html.QuerySelector("[data-draft-field=documentIds]")!.GetAttribute("value"));
        Assert.Single(setup.Module.Of("restoreDraftBody"));
        await setup.Form.UntilAsync(() => setup.Module.Of("focusField").Any(c => c.Args[0] is "title"), "el foco pasa al primer campo");
        await setup.Form.UntilAsync(() => setup.Module.Of("fieldsChanged").Any(), "el editor mira los campos ya pintados");
    }

    // ── Portada ───────────────────────────────────────────────────────────

    [Fact]
    public async Task Guardar_con_el_teclado_desde_la_direccion_vacia_no_quita_la_portada_de_la_biblioteca()
    {
        var setup = await OpenAsync(Article(a => a.CoverImageId = ImageA));

        await setup.Form.ChangeAsync("coverUrl", ""); // Ctrl+S avisa del campo con el foco aunque nadie haya escrito
        await setup.Form.ClickAsync("saveTop");

        Assert.Equal(ImageA, Assert.Single(setup.Update.Received).Article.CoverImageId);
    }

    [Fact]
    public async Task La_portada_de_la_biblioteca_se_enseña_sin_direccion_escrita_y_se_conserva_al_guardar()
    {
        var setup = await OpenAsync(Article(a => a.CoverImageId = ImageA));
        await setup.Form.UntilAsync(() => setup.Form.Has($"img[src='/uploads/{ImageA}-1600.webp']"), "la imagen de la biblioteca");

        var html = setup.Form.Html();
        var img = html.QuerySelector("#coverImage")!;
        Assert.Equal("Un tejado con paneles", img.GetAttribute("alt"));
        Assert.Equal("no-referrer", img.GetAttribute("referrerpolicy"));
        Assert.Contains("tejado.jpg", CoverSection(setup));
        Assert.Equal(string.Empty, html.QuerySelector("#coverUrl")!.GetAttribute("value") ?? string.Empty);
        Assert.Equal($"/uploads/{ImageA}-1600.webp", html.QuerySelector("#coverOpen")!.GetAttribute("href"));
        Assert.Equal("_blank", html.QuerySelector("#coverOpen")!.GetAttribute("target"));

        await setup.Form.ClickAsync("saveTop");
        var dto = Assert.Single(setup.Update.Received).Article;
        Assert.Equal((ImageA, null), (dto.CoverImageId, dto.CoverImageUrl));
    }

    [Fact]
    public async Task Escribir_una_direccion_externa_sustituye_la_imagen_de_la_biblioteca_y_se_ve_con_no_referrer()
    {
        var setup = await OpenAsync(Article(a => a.CoverImageId = ImageA));

        await setup.Form.ChangeAsync("coverUrl", "https://fuera.example/otra.jpg");

        Assert.Equal("no-referrer", setup.Form.Html().QuerySelector("img[src='https://fuera.example/otra.jpg']")!.GetAttribute("referrerpolicy"));
        await setup.Form.ClickAsync("saveTop");
        var dto = Assert.Single(setup.Update.Received).Article;
        Assert.Equal((null, "https://fuera.example/otra.jpg"), (dto.CoverImageId, dto.CoverImageUrl));
    }

    [Fact]
    public async Task Quitar_la_portada_vacia_la_imagen_y_la_direccion()
    {
        var setup = await OpenAsync(Article(a => a.CoverImageUrl = "https://fuera.example/p.jpg"));

        await setup.Form.ClickAsync("coverRemove");
        await setup.Form.ClickAsync("saveTop");

        var dto = Assert.Single(setup.Update.Received).Article;
        Assert.Equal((null, null), (dto.CoverImageId, dto.CoverImageUrl));
        Assert.False(setup.Form.Has("#coverRemove"));
    }

    [Fact]
    public async Task Sin_portada_se_enseña_la_imagen_del_cuerpo_pero_no_se_guarda_como_portada()
    {
        var setup = await OpenAsync(Article(), inherited: "/uploads/del-cuerpo-1600.webp");

        Assert.NotNull(setup.Form.Html().QuerySelector("img[src='/uploads/del-cuerpo-1600.webp']"));
        Assert.Contains("no tiene portada propia", CoverSection(setup));
        Assert.False(setup.Form.Has("#coverRemove")); // no hay portada que quitar

        await setup.Form.ClickAsync("saveTop");
        var dto = Assert.Single(setup.Update.Received).Article;
        Assert.Equal((null, null), (dto.CoverImageId, dto.CoverImageUrl));
    }

    [Fact]
    public async Task Alternar_ajustar_y_llenar_solo_cambia_como_se_ve()
    {
        var setup = await OpenAsync(Article(a => a.CoverImageUrl = "https://fuera.example/p.jpg"));
        Assert.Contains("object-cover", setup.Form.Html().QuerySelector("#coverImage")!.ClassName);

        await setup.Form.ClickAsync("coverFit");

        Assert.Contains("object-contain", setup.Form.Html().QuerySelector("#coverImage")!.ClassName);
        Assert.Equal("false", setup.Form.Html().QuerySelector("#coverFit")!.GetAttribute("aria-pressed"));
    }

    [Fact]
    public async Task Si_la_imagen_no_carga_se_avisa()
    {
        var setup = await OpenAsync(Article(a => a.CoverImageUrl = "https://fuera.example/rota.jpg"));
        Assert.DoesNotContain("No se pudo cargar", CoverSection(setup));

        await setup.Form.RaiseAsync("coverImage", "onerror", new Microsoft.AspNetCore.Components.Web.ErrorEventArgs());

        Assert.Contains("No se pudo cargar la imagen", setup.Form.Text("section[aria-labelledby=coverTitle] [role=alert]"));
    }

    [Fact]
    public async Task Avisa_si_otro_contenido_ya_usa_la_imagen_y_si_no_tiene_texto_alternativo()
    {
        var uses = new[]
        {
            new MediaUse(MediaOwner.Articulo, "otro", "Guía de baterías", "Publicado", MediaPlace.Portada),
            new MediaUse(MediaOwner.Articulo, ArticleId, "Este mismo", "Borrador", MediaPlace.Cuerpo)
        };
        var setup = await OpenAsync(Article(a => a.CoverImageId = ImageB), uses: uses);
        await setup.Form.UntilAsync(() => setup.Form.Has("section[aria-labelledby=coverTitle] p[role=status]"), "los avisos de la imagen");

        var text = CoverSection(setup);
        Assert.Contains("también se usa en el artículo «Guía de baterías» (portada)", text);
        Assert.DoesNotContain("Este mismo", text); // el propio artículo no cuenta
        Assert.Contains("no tiene un texto alternativo escrito por una persona", text);
        Assert.NotNull(setup.Form.Html().QuerySelector("a[href='/admin/imagenes']"));
    }

    [Fact]
    public async Task Sin_permiso_de_medios_el_aviso_de_texto_alternativo_no_enlaza_a_la_biblioteca()
    {
        var setup = await OpenAsync(Article(a => a.CoverImageId = ImageB), AdminRole.Autor);
        await setup.Form.UntilAsync(() => CoverSection(setup).Contains("texto alternativo"), "el aviso");

        Assert.False(setup.Form.Has("a[href='/admin/imagenes']"));
    }

    [Fact]
    public async Task Elegir_de_la_biblioteca_guarda_solo_el_id_y_lo_cuenta_como_cambio()
    {
        var setup = await OpenAsync(Article(a => a.CoverImageUrl = "https://fuera.example/p.jpg"));

        var picking = setup.Form.ClickAsync("coverPick");
        await setup.Form.UntilAsync(() => setup.Form.Has("dialog"), "se abre la biblioteca");
        await setup.Form.ClickTextAsync("tejado.jpg");
        await setup.Form.ClickTextAsync("Usar esta imagen");
        await picking;

        Assert.Equal(ImageA, setup.Form.Html().QuerySelector("[data-draft-field=coverImageId]")!.GetAttribute("value"));
        Assert.Equal(string.Empty, setup.Form.Html().QuerySelector("#coverUrl")!.GetAttribute("value") ?? string.Empty);
        await setup.Form.UntilAsync(() => setup.Module.Of("fieldsChanged").Any(), "el editor cuenta el cambio");
        await setup.Form.ClickAsync("saveTop");
        var dto = Assert.Single(setup.Update.Received).Article;
        Assert.Equal((ImageA, null), (dto.CoverImageId, dto.CoverImageUrl));
    }

    // ── Documentos ────────────────────────────────────────────────────────

    [Fact]
    public async Task Los_documentos_enseñan_el_contador_y_los_del_cuerpo_no_se_quitan_desde_aqui()
    {
        var article = Article(a =>
        {
            a.DocumentIds = [DocA, DocB];
            a.Blocks = [new ContentDocumentBlockDto { DocumentId = DocB, Title = "Factura" }];
        });
        var setup = await OpenAsync(article, documents: [Document(DocA, "Guía de ayudas"), Document(DocB, "Factura tipo")]);

        Assert.Equal("2 de 3", setup.Form.Text("#documentsCount"));
        Assert.Contains("Guía de ayudas", setup.Form.Text("section[aria-labelledby=documentsTitle] ul"));
        Assert.True(setup.Form.Has($"#removeDocument-{DocA}"));
        Assert.False(setup.Form.Has($"#removeDocument-{DocB}"));
        Assert.Contains("En el cuerpo", setup.Form.Text("section[aria-labelledby=documentsTitle] ul"));
    }

    [Fact]
    public async Task Quitar_un_documento_lo_saca_de_la_lista_y_de_lo_que_se_guarda()
    {
        var setup = await OpenAsync(Article(a => a.DocumentIds = [DocA, DocB]), documents: [Document(DocA, "Guía de ayudas"), Document(DocB, "Factura tipo")]);

        await setup.Form.ClickAsync($"removeDocument-{DocA}");

        Assert.Equal("1 de 3", setup.Form.Text("#documentsCount"));
        await setup.Form.ClickAsync("saveTop");
        Assert.Equal([DocB], Assert.Single(setup.Update.Received).Article.DocumentIds);
    }

    [Fact]
    public async Task Los_documentos_sin_nombre_conocido_se_buscan_y_sin_ninguno_se_invita_a_elegir()
    {
        var withDocs = await OpenAsync(Article(a => a.DocumentIds = [DocC]), documents: []);
        var without = await OpenAsync(Article());

        Assert.Contains("Tabla de consumos", withDocs.Form.Text("section[aria-labelledby=documentsTitle] ul"));
        Assert.Contains("Todavía no hay documentos adjuntos", without.Form.Text("section[aria-labelledby=documentsTitle]"));
    }

    [Fact]
    public async Task Elegir_documentos_marca_los_que_ya_hay_y_añade_los_nuevos()
    {
        var setup = await OpenAsync(Article(a => a.DocumentIds = [DocA]), documents: [Document(DocA, "Guía de ayudas")]);

        var picking = setup.Form.ClickAsync("addDocuments");
        await setup.Form.UntilAsync(() => setup.Form.Has("dialog input[type=checkbox]"), "se abre la biblioteca");
        Assert.True(setup.Form.Html().QuerySelectorAll("dialog input[type=checkbox]").First().HasAttribute("checked")); // el que ya está
        await setup.Form.ClickTextAsync("Usar la selección");
        await picking;

        Assert.Equal("1 de 3", setup.Form.Text("#documentsCount"));
        Assert.Equal(DocA, setup.Form.Html().QuerySelector("[data-draft-field=documentIds]")!.GetAttribute("value"));
    }

    // ── Accesibilidad ─────────────────────────────────────────────────────

    [Fact]
    public async Task Cada_control_tiene_su_etiqueta_y_el_editor_va_dentro_del_mismo_formulario()
    {
        var setup = await OpenAsync(Article());
        var html = setup.Form.Html();

        foreach (var id in new[] { "title", "slug", "summary", "authorId", "status", "category", "subcategory", "coverUrl" })
            Assert.NotNull(html.QuerySelector($"label[for={id}]"));
        Assert.Equal("articleForm", html.QuerySelector("#contentBlocksEditor")!.Closest("form")!.Id);
    }
}
